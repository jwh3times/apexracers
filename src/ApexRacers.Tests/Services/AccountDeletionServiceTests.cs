using System.Data.Common;
using ApexRacers.Api.Services;
using ApexRacers.Core;
using ApexRacers.Core.Models;
using ApexRacers.Data;
using ApexRacers.Data.EntityConfigurations;
using ApexRacers.Tests.Helpers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace ApexRacers.Tests.Services;

/// <summary>
/// The account-deletion module (#632) against migrated PostgreSQL: due-at comparisons are
/// <see cref="DateTimeOffset"/> queries, and removal runs into the production <c>user_erasure</c>
/// fence and the cascading foreign keys, none of which SQLite reproduces.
/// </summary>
[Collection(PostgreSqlCollection.Name)]
public sealed class AccountDeletionServiceTests(PostgreSqlFixture postgres)
{
    private const string Password = "Pass1234";
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_request_puts_the_account_into_Pending_Deletion_for_seven_days_and_signs_out_every_session()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("leaving");
        await h.Tokens.IssueAsync(user.Id, Ct);
        await h.Tokens.IssueAsync(user.Id, Ct);
        h.Db.KnownDevices.Add(Device(user.Id));
        await h.Db.SaveChangesAsync(Ct);

        var dueAt = await h.Service.RequestAsync(user.Id, Password, "  LEAVING@example.test ", Ct);

        Assert.Equal(Start + TimeSpan.FromDays(7), dueAt);
        Assert.Equal(dueAt, await h.Service.PendingDueAtAsync(user.Id, Ct));
        var request = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((user.Id, Start, AccountDeletionSource.SelfService), (request.UserId, request.RequestedAt, request.Source));
        Assert.Null(request.RequestedByAdminId);
        Assert.All(await h.Db.RefreshTokens.AsNoTracking().ToListAsync(Ct), t => Assert.NotNull(t.RevokedAt));
        Assert.Empty(await h.Db.KnownDevices.AsNoTracking().ToListAsync(Ct));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("WrongPass")]
    public async Task A_wrong_password_is_refused_and_records_nothing(string? password)
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("careful");
        await h.Tokens.IssueAsync(user.Id, Ct);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(
            () => h.Service.RequestAsync(user.Id, password, user.Email, Ct));

        Assert.Equal(AccountDeletionService.PasswordRefused, refused.Message);
        await AssertNothingRecordedAsync(h, user.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("someone-else@example.test")]
    public async Task A_wrong_typed_email_is_refused_and_records_nothing(string? typed)
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("typo");
        await h.Tokens.IssueAsync(user.Id, Ct);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(
            () => h.Service.RequestAsync(user.Id, Password, typed, Ct));

        Assert.Equal(AccountDeletionService.EmailMismatch, refused.Message);
        await AssertNothingRecordedAsync(h, user.Id);
    }

    [Fact]
    public async Task The_only_Admin_is_refused_and_records_nothing()
    {
        await using var h = await HarnessAsync();
        var admin = await h.UserAsync("sole-admin", "Admin");
        await h.UserAsync("standard");
        await h.Tokens.IssueAsync(admin.Id, Ct);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(
            () => h.Service.RequestAsync(admin.Id, Password, admin.Email, Ct));

        Assert.Equal(AccountDeletionService.LastAdmin, refused.Message);
        await AssertNothingRecordedAsync(h, admin.Id);
    }

    [Fact]
    public async Task An_Admin_can_leave_while_another_Admin_remains_but_the_last_one_cannot_follow()
    {
        await using var h = await HarnessAsync();
        var first = await h.UserAsync("first-admin", "Admin");
        var second = await h.UserAsync("second-admin", "Admin");

        await h.Service.RequestAsync(first.Id, Password, first.Email, Ct);

        // The first Admin is pending, so the second is now the only operator left.
        var refused = await Assert.ThrowsAsync<InvalidOperationException>(
            () => h.Service.RequestAsync(second.Id, Password, second.Email, Ct));
        Assert.Equal(AccountDeletionService.LastAdmin, refused.Message);
        Assert.Null(await h.Service.PendingDueAtAsync(second.Id, Ct));
    }

    [Fact]
    public async Task A_User_holding_a_Driver_grant_can_request_deletion_like_anyone_else()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("linked");
        var proof = new DriverProofReceipt
        {
            Id = Guid.NewGuid(), UserId = user.Id, CustomerId = 2001, Provenance = DataProvenance.Demo,
            VerifiedAt = Start.AddDays(-1), Authority = "controlled-synthetic",
        };
        h.Db.DriverProofReceipts.Add(proof);
        h.Db.DriverAuthorizationGrants.Add(new DriverAuthorizationGrant
        {
            Id = Guid.NewGuid(), UserId = user.Id, CustomerId = 2001, Provenance = DataProvenance.Demo,
            ProofReceiptId = proof.Id, ProofValid = true, PersonalConsentVersion = DriverAuthorizationPolicy.PersonalConsentVersion,
        });
        await h.Db.SaveChangesAsync(Ct);
        await h.Tokens.IssueAsync(user.Id, Ct);
        var before = await h.Db.DriverAuthorizationGrants.AsNoTracking().SingleAsync(Ct);

        var dueAt = await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);

        Assert.Equal(Start + TimeSpan.FromDays(7), dueAt);
        Assert.Equal(dueAt, await h.Service.PendingDueAtAsync(user.Id, Ct));
        Assert.All(await h.Db.RefreshTokens.AsNoTracking().ToListAsync(Ct), t => Assert.NotNull(t.RevokedAt));
        Assert.Equal("Your ApexRacers account is scheduled for deletion", Assert.Single(h.Emails.Sent).Subject);
        // Nothing is done to the grant before the grace period ends, so cancelling can keep it.
        var after = await h.Db.DriverAuthorizationGrants.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((before.Revision, true, true, DriverAuthorizationPolicy.PersonalConsentVersion),
            (after.Revision, after.BindingActive, after.ProofValid, after.PersonalConsentVersion));
    }

    [Fact]
    public async Task Asking_again_while_pending_keeps_the_original_due_date()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("twice");
        var first = await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);

        h.Clock.Advance(TimeSpan.FromDays(2));
        var second = await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);

        Assert.Equal(first, second);
        Assert.Single(await h.Db.AccountDeletionRequests.AsNoTracking().ToListAsync(Ct));
        Assert.Single(h.Emails.Sent);
    }

    // ── Admin-started deletion (#635) ──────────────────────────────────────────

    [Fact]
    public async Task An_Admin_started_deletion_records_the_Admin_and_reason_and_behaves_as_a_self_service_request()
    {
        await using var h = await HarnessAsync();
        var admin = await h.UserAsync("operator", "Admin");
        var user = await h.UserAsync("emailed-us");
        await h.Tokens.IssueAsync(user.Id, Ct);
        h.Db.KnownDevices.Add(Device(user.Id));
        await h.Db.SaveChangesAsync(Ct);

        var started = await h.Service.RequestByAdminAsync(user.Id, admin.Id, "  Asked by email on 1 December.  ", Ct);

        Assert.Equal((Start + TimeSpan.FromDays(7), false), (started.DeletionDueAt, started.AlreadyPending));
        Assert.Equal(started.DeletionDueAt, await h.Service.PendingDueAtAsync(user.Id, Ct));
        var request = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((user.Id, AccountDeletionSource.Admin, (Guid?)admin.Id, "Asked by email on 1 December."),
            (request.UserId, request.Source, request.RequestedByAdminId, request.Reason));
        Assert.All(await h.Db.RefreshTokens.AsNoTracking().ToListAsync(Ct), t => Assert.NotNull(t.RevokedAt));
        Assert.Empty(await h.Db.KnownDevices.AsNoTracking().ToListAsync(Ct));

        // The User gets the same email and cancel link a self-service request sends.
        var requested = Assert.Single(h.Emails.Sent);
        Assert.Equal((user.Email, "Your ApexRacers account is scheduled for deletion"), (requested.To, requested.Subject));
        Assert.StartsWith($"https://test.apexracers.gg/cancel-deletion?request={request.Id:D}&token=", LinkIn(requested));
        Assert.Equal(AccountDeletionLinkOutcome.Cancelled,
            await h.Service.CancelByLinkAsync(request.Id, EmailLinks.TokenFrom(requested), Ct));
        Assert.Null(await h.Service.PendingDueAtAsync(user.Id, Ct));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task An_Admin_started_deletion_without_a_reason_is_refused_and_records_nothing(string? reason)
    {
        await using var h = await HarnessAsync();
        var admin = await h.UserAsync("operator", "Admin");
        var user = await h.UserAsync("no-reason");
        await h.Tokens.IssueAsync(user.Id, Ct);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(
            () => h.Service.RequestByAdminAsync(user.Id, admin.Id, reason, Ct));

        Assert.Equal(AccountDeletionService.ReasonRequired, refused.Message);
        await AssertNothingRecordedAsync(h, user.Id);
        Assert.Empty(h.Emails.Sent);
    }

    [Fact]
    public async Task An_Admin_started_deletion_keeps_a_reason_up_to_the_column_limit_and_refuses_a_longer_one()
    {
        await using var h = await HarnessAsync();
        var admin = await h.UserAsync("operator", "Admin");
        var kept = await h.UserAsync("long-reason");
        var refusedUser = await h.UserAsync("too-long-reason");

        await h.Service.RequestByAdminAsync(kept.Id, admin.Id, new string('r', AccountDeletionRequestConfiguration.TextMaxLength), Ct);
        var refused = await Assert.ThrowsAsync<InvalidOperationException>(
            () => h.Service.RequestByAdminAsync(refusedUser.Id, admin.Id, new string('r', AccountDeletionRequestConfiguration.TextMaxLength + 1), Ct));

        Assert.Equal(AccountDeletionService.ReasonTooLong, refused.Message);
        Assert.Equal(AccountDeletionRequestConfiguration.TextMaxLength, (await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct)).Reason!.Length);
        Assert.Null(await h.Service.PendingDueAtAsync(refusedUser.Id, Ct));
    }

    [Fact]
    public async Task An_Admin_cannot_start_a_deletion_for_the_only_Admin_or_for_a_User_who_does_not_exist()
    {
        await using var h = await HarnessAsync();
        var admin = await h.UserAsync("sole-admin", "Admin");
        await h.Tokens.IssueAsync(admin.Id, Ct);

        var lastAdmin = await Assert.ThrowsAsync<InvalidOperationException>(
            () => h.Service.RequestByAdminAsync(admin.Id, admin.Id, "Asked to leave.", Ct));
        var unknown = await Assert.ThrowsAsync<KeyNotFoundException>(
            () => h.Service.RequestByAdminAsync(Guid.NewGuid(), admin.Id, "Asked to leave.", Ct));

        Assert.Equal(AccountDeletionService.LastAdmin, lastAdmin.Message);
        Assert.Equal(AccountDeletionService.UserNotFound, unknown.Message);
        await AssertNothingRecordedAsync(h, admin.Id);
        Assert.Empty(h.Emails.Sent);
    }

    [Fact]
    public async Task An_Admin_started_deletion_for_an_account_already_pending_keeps_the_original_request()
    {
        await using var h = await HarnessAsync();
        var admin = await h.UserAsync("operator", "Admin");
        var user = await h.UserAsync("asked-twice");
        var first = await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);

        h.Clock.Advance(TimeSpan.FromDays(2));
        var second = await h.Service.RequestByAdminAsync(user.Id, admin.Id, "Also emailed us.", Ct);

        // Said, so the Admin page doesn't claim a fresh email went out.
        Assert.Equal((first, true), (second.DeletionDueAt, second.AlreadyPending));
        var request = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((AccountDeletionSource.SelfService, (Guid?)null, (string?)null),
            (request.Source, request.RequestedByAdminId, request.Reason));
        Assert.Single(h.Emails.Sent);
    }

    [Fact]
    public async Task The_pending_list_shows_each_open_request_by_due_date_with_its_source_and_stuck_state()
    {
        await using var h = await HarnessAsync();
        var admin = await h.UserAsync("operator", "Admin");
        var selfService = await h.UserAsync("self-service");
        var cancelled = await h.UserAsync("changed-mind");
        await h.Service.RequestAsync(selfService.Id, Password, selfService.Email, Ct);
        await h.Service.RequestAsync(cancelled.Id, Password, cancelled.Email, Ct);
        await h.Service.CancelAsync(cancelled.Id, Ct);
        h.Clock.Advance(TimeSpan.FromDays(1));
        var byAdmin = await h.UserAsync("by-admin");
        await h.Service.RequestByAdminAsync(byAdmin.Id, admin.Id, "Emailed from the account's address.", Ct);
        // The cleanup pass claimed the self-service request and couldn't move it on.
        var claimedAt = Start + TimeSpan.FromDays(8);
        await h.Db.AccountDeletionRequests.Where(r => r.UserId == selfService.Id).ExecuteUpdateAsync(u => u
            .SetProperty(r => r.StartedAt, claimedAt)
            .SetProperty(r => r.StuckAt, claimedAt)
            .SetProperty(r => r.StuckCause, AccountDeletionCleanup.JournalUnavailable), Ct);

        var pending = await h.Service.ListPendingAsync(Ct);

        Assert.Collection(pending,
            first =>
            {
                Assert.Equal((selfService.Id, "self-service@example.test", "self-service", "selfService"),
                    (first.UserId, first.Email, first.DisplayName, first.Source));
                Assert.Equal((Start, Start + TimeSpan.FromDays(7)), (first.RequestedAt, first.DueAt));
                Assert.Equal(((DateTimeOffset?)claimedAt, (DateTimeOffset?)claimedAt, AccountDeletionCleanup.JournalUnavailable),
                    (first.StartedAt, first.StuckAt, first.StuckCause));
                Assert.Null(first.RequestedByAdminEmail);
                Assert.Null(first.Reason);
            },
            second =>
            {
                Assert.Equal((byAdmin.Id, "admin", "operator@example.test", "Emailed from the account's address."),
                    (second.UserId, second.Source, second.RequestedByAdminEmail, second.Reason));
                Assert.Equal(Start + TimeSpan.FromDays(8), second.DueAt);
                Assert.Null(second.StartedAt);
                Assert.Null(second.StuckAt);
                Assert.Null(second.StuckCause);
            });
    }

    [Fact]
    public async Task The_pending_list_keeps_an_Admin_request_whose_Admin_account_has_since_gone()
    {
        await using var h = await HarnessAsync();
        await h.UserAsync("remaining-admin", "Admin");
        var departed = await h.UserAsync("departed-admin", "Admin");
        var user = await h.UserAsync("asked-by-email");
        await h.Service.RequestByAdminAsync(user.Id, departed.Id, "Asked by email.", Ct);
        Assert.True((await h.Users.DeleteAsync(departed)).Succeeded);

        var entry = Assert.Single(await h.Service.ListPendingAsync(Ct));

        Assert.Equal((user.Id, "admin", (string?)null, "Asked by email."),
            (entry.UserId, entry.Source, entry.RequestedByAdminEmail, entry.Reason));
    }

    [Fact]
    public async Task A_due_Admin_started_request_removes_a_grantless_account_like_any_other()
    {
        await using var h = await HarnessAsync();
        var admin = await h.UserAsync("operator", "Admin");
        var user = await h.UserAsync("due-by-admin");
        await h.Service.RequestByAdminAsync(user.Id, admin.Id, "Asked by email.", Ct);
        h.Clock.Advance(TimeSpan.FromDays(7));

        Assert.Equal(1, await h.RemoveDueAsync());

        Assert.False(await h.Db.Users.AnyAsync(u => u.Id == user.Id, Ct));
        Assert.Empty(await h.Service.ListPendingAsync(Ct));
    }

    // ── The emailed cancel link (#633) ─────────────────────────────────────────

    [Fact]
    public async Task A_request_emails_a_cancel_link_that_cancels_it_and_confirms_by_email()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("emailed");

        var dueAt = await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);

        var requested = Assert.Single(h.Emails.Sent);
        Assert.Equal((user.Email, "Your ApexRacers account is scheduled for deletion"), (requested.To, requested.Subject));
        Assert.Contains("8 December 2026 at 12:00 UTC", requested.TextBody);
        var request = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.StartsWith(
            $"https://test.apexracers.gg/cancel-deletion?request={request.Id:D}&token=",
            LinkIn(requested));

        h.Clock.Advance(TimeSpan.FromDays(3));
        var outcome = await h.Service.CancelByLinkAsync(request.Id, EmailLinks.TokenFrom(requested), Ct);

        Assert.Equal(AccountDeletionLinkOutcome.Cancelled, outcome);
        Assert.Null(await h.Service.PendingDueAtAsync(user.Id, Ct));
        Assert.Equal(Start + TimeSpan.FromDays(3),
            (await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct)).CancelledAt);
        Assert.Equal(2, h.Emails.Sent.Count);
        Assert.Equal((user.Email, "Your ApexRacers account deletion was cancelled"), (h.Emails.Last!.To, h.Emails.Last.Subject));
        Assert.Equal(Start + TimeSpan.FromDays(7), dueAt);
    }

    [Fact]
    public async Task The_link_works_until_just_before_due_at_and_is_refused_from_due_at_on()
    {
        await using var h = await HarnessAsync();
        var early = await h.UserAsync("just-in-time");
        var late = await h.UserAsync("too-slow");
        var earlyLink = await h.RequestAndReadLinkAsync(early);
        var lateLink = await h.RequestAndReadLinkAsync(late);

        h.Clock.Advance(TimeSpan.FromDays(7) - TimeSpan.FromSeconds(1));
        Assert.Equal(AccountDeletionLinkOutcome.Cancelled, await h.Service.CancelByLinkAsync(earlyLink.RequestId, earlyLink.Token, Ct));

        h.Clock.Advance(TimeSpan.FromSeconds(1));
        h.Emails.Clear();
        Assert.Equal(AccountDeletionLinkOutcome.Expired, await h.Service.CancelByLinkAsync(lateLink.RequestId, lateLink.Token, Ct));

        Assert.NotNull(await h.Service.PendingDueAtAsync(late.Id, Ct));
        Assert.Empty(h.Emails.Sent);
    }

    [Fact]
    public async Task A_link_for_a_request_cancelled_by_sign_in_reports_it_cancelled_and_sends_no_second_email()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("signed-in-instead");
        var link = await h.RequestAndReadLinkAsync(user);

        await h.Service.CancelAsync(user.Id, Ct);
        Assert.Equal("Your ApexRacers account deletion was cancelled", Assert.Single(h.Emails.Sent).Subject);

        Assert.Equal(AccountDeletionLinkOutcome.AlreadyCancelled, await h.Service.CancelByLinkAsync(link.RequestId, link.Token, Ct));
        Assert.Equal(AccountDeletionLinkOutcome.AlreadyCancelled, await h.Service.CancelByLinkAsync(link.RequestId, link.Token, Ct));
        Assert.Single(h.Emails.Sent);
    }

    [Fact]
    public async Task A_second_click_on_a_used_link_reports_it_cancelled_and_sends_no_second_email()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("double-click");
        var link = await h.RequestAndReadLinkAsync(user);

        Assert.Equal(AccountDeletionLinkOutcome.Cancelled, await h.Service.CancelByLinkAsync(link.RequestId, link.Token, Ct));
        Assert.Equal(AccountDeletionLinkOutcome.AlreadyCancelled, await h.Service.CancelByLinkAsync(link.RequestId, link.Token, Ct));
        await h.Service.CancelAsync(user.Id, Ct);

        Assert.Single(h.Emails.Sent);
    }

    [Fact]
    public async Task A_link_for_a_request_the_cleanup_pass_has_claimed_is_refused()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("being-removed");
        var link = await h.RequestAndReadLinkAsync(user);
        await h.Db.AccountDeletionRequests.ExecuteUpdateAsync(u => u.SetProperty(r => r.StartedAt, Start), Ct);

        Assert.Equal(AccountDeletionLinkOutcome.AlreadyStarted, await h.Service.CancelByLinkAsync(link.RequestId, link.Token, Ct));
        Assert.Null((await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct)).CancelledAt);
        Assert.Empty(h.Emails.Sent);
    }

    [Fact]
    public async Task A_link_cannot_cancel_another_Users_request()
    {
        await using var h = await HarnessAsync();
        var mine = await h.RequestAndReadLinkAsync(await h.UserAsync("mine"));
        var other = await h.UserAsync("theirs");
        var theirs = await h.RequestAndReadLinkAsync(other);

        Assert.Equal(AccountDeletionLinkOutcome.Invalid, await h.Service.CancelByLinkAsync(theirs.RequestId, mine.Token, Ct));
        Assert.Equal(AccountDeletionLinkOutcome.Invalid, await h.Service.CancelByLinkAsync(mine.RequestId, theirs.Token, Ct));

        Assert.NotNull(await h.Service.PendingDueAtAsync(other.Id, Ct));
        Assert.All(await h.Db.AccountDeletionRequests.AsNoTracking().ToListAsync(Ct), r => Assert.Null(r.CancelledAt));
        Assert.Empty(h.Emails.Sent);
    }

    [Fact]
    public async Task A_link_from_an_earlier_request_cannot_cancel_a_later_one()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("asked-twice");
        var first = await h.RequestAndReadLinkAsync(user);
        await h.Service.CancelAsync(user.Id, Ct);
        var second = await h.RequestAndReadLinkAsync(user);

        Assert.Equal(AccountDeletionLinkOutcome.Invalid, await h.Service.CancelByLinkAsync(second.RequestId, first.Token, Ct));
        Assert.Equal(AccountDeletionLinkOutcome.AlreadyCancelled, await h.Service.CancelByLinkAsync(first.RequestId, first.Token, Ct));
        Assert.NotNull(await h.Service.PendingDueAtAsync(user.Id, Ct));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-token")]
    public async Task A_missing_or_garbled_token_is_refused(string? token)
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("garbled");
        var link = await h.RequestAndReadLinkAsync(user);

        Assert.Equal(AccountDeletionLinkOutcome.Invalid, await h.Service.CancelByLinkAsync(link.RequestId, token, Ct));
        Assert.Equal(AccountDeletionLinkOutcome.Invalid, await h.Service.CancelByLinkAsync(Guid.NewGuid(), link.Token, Ct));
        Assert.NotNull(await h.Service.PendingDueAtAsync(user.Id, Ct));
    }

    [Fact]
    public async Task A_password_reset_ends_the_link_as_the_email_says_but_signing_in_still_cancels()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("reset-meanwhile");
        var link = await h.RequestAndReadLinkAsync(user);
        // UserManager.ResetPasswordAsync rotates the security stamp, as every Identity credential change does.
        Assert.True((await h.Users.UpdateSecurityStampAsync(user)).Succeeded);

        Assert.Equal(AccountDeletionLinkOutcome.Invalid, await h.Service.CancelByLinkAsync(link.RequestId, link.Token, Ct));
        Assert.NotNull(await h.Service.PendingDueAtAsync(user.Id, Ct));

        await h.Service.CancelAsync(user.Id, Ct);
        Assert.Null(await h.Service.PendingDueAtAsync(user.Id, Ct));
    }

    [Fact]
    public async Task A_link_whose_account_has_been_removed_is_refused()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("already-gone");
        var link = await h.RequestAndReadLinkAsync(user);
        h.Clock.Advance(TimeSpan.FromDays(7));
        Assert.Equal(1, await h.RemoveDueAsync());

        Assert.Equal(AccountDeletionLinkOutcome.Invalid, await h.Service.CancelByLinkAsync(link.RequestId, link.Token, Ct));
        Assert.Empty(h.Emails.Sent);
    }

    [Fact]
    public async Task Cancelling_through_sign_in_sends_one_cancellation_email_and_nothing_when_nothing_is_pending()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("sign-in-cancel");
        await h.UserAsync("never-pending");
        await h.RequestAndReadLinkAsync(user);

        await h.Service.CancelAsync(user.Id, Ct);
        await h.Service.CancelAsync(user.Id, Ct);

        var cancelled = Assert.Single(h.Emails.Sent);
        Assert.Equal((user.Email, "Your ApexRacers account deletion was cancelled"), (cancelled.To, cancelled.Subject));
        Assert.Contains("https://test.apexracers.gg/login", cancelled.TextBody);
    }

    private static string LinkIn(Api.Services.Email.OutboundEmail email) =>
        email.TextBody.Split((char[])['\n', ' '], StringSplitOptions.RemoveEmptyEntries)
            .Single(word => word.StartsWith("https://test.apexracers.gg/cancel-deletion", StringComparison.Ordinal));

    [Fact]
    public async Task A_cancelled_request_ends_Pending_Deletion_and_is_never_acted_on()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("changed-mind");
        await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);

        h.Clock.Advance(TimeSpan.FromDays(3));
        await h.Service.CancelAsync(user.Id, Ct);

        Assert.Null(await h.Service.PendingDueAtAsync(user.Id, Ct));
        var request = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(Start + TimeSpan.FromDays(3), request.CancelledAt);

        h.Clock.Advance(TimeSpan.FromDays(30));
        Assert.Equal(0, await h.RemoveDueAsync());
        Assert.True(await h.Db.Users.AnyAsync(u => u.Id == user.Id, Ct));
        Assert.Null((await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct)).StartedAt);
    }

    [Fact]
    public async Task Cancelling_with_nothing_pending_changes_nothing()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("never-asked");

        await h.Service.CancelAsync(user.Id, Ct);

        Assert.Empty(await h.Db.AccountDeletionRequests.AsNoTracking().ToListAsync(Ct));
    }

    [Fact]
    public async Task A_request_already_claimed_by_the_cleanup_pass_cannot_be_cancelled()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("too-late");
        await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);
        await h.Db.AccountDeletionRequests.ExecuteUpdateAsync(u => u.SetProperty(r => r.StartedAt, Start), Ct);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => h.Service.CancelAsync(user.Id, Ct));

        Assert.Equal(AccountDeletionService.AlreadyStarted, refused.Message);
        Assert.NotNull(await h.Service.PendingDueAtAsync(user.Id, Ct));
    }

    [Fact]
    public async Task A_request_that_is_not_due_yet_removes_nothing()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("waiting");
        await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);

        h.Clock.Advance(TimeSpan.FromDays(7) - TimeSpan.FromSeconds(1));

        Assert.Equal(0, await h.RemoveDueAsync());
        Assert.True(await h.Db.Users.AnyAsync(u => u.Id == user.Id, Ct));
        Assert.Null((await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct)).StartedAt);
    }

    [Fact]
    public async Task A_due_request_removes_a_grantless_account_and_its_address_can_register_again()
    {
        await using var h = await HarnessAsync();
        var leaving = await h.UserAsync("gone");
        var staying = await h.UserAsync("staying");
        await h.Service.RequestAsync(leaving.Id, Password, leaving.Email, Ct);

        h.Clock.Advance(TimeSpan.FromDays(7));

        Assert.Equal(1, await h.RemoveDueAsync());
        Assert.Equal([staying.Id], await h.Db.Users.AsNoTracking().Select(u => u.Id).ToListAsync(Ct));
        Assert.Empty(await h.Db.AccountDeletionRequests.AsNoTracking().ToListAsync(Ct));

        var again = await h.UserAsync("gone");
        Assert.NotEqual(leaving.Id, again.Id);
        Assert.Null(await h.Service.PendingDueAtAsync(again.Id, Ct));
    }

    [Fact]
    public async Task A_removal_the_database_refuses_stays_pending_marked_stuck_and_is_retried()
    {
        await using var h = await HarnessAsync();
        var refused = await h.UserAsync("refused");
        var removable = await h.UserAsync("removable");
        await h.Service.RequestAsync(refused.Id, Password, refused.Email, Ct);
        await h.Service.RequestAsync(removable.Id, Password, removable.Email, Ct);
        // A fixture-only fence standing in for user_erasure refusing the row (an unfinished
        // publication release naming the User, say), so the stuck path runs without a topology.
        // A function body can't take a bound parameter; the only value spliced in is a Guid.
        var fence = $"""
            CREATE FUNCTION identity.refuse_one_user() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF OLD."Id" = '{refused.Id:D}' THEN RAISE EXCEPTION 'synthetic refusal' USING ERRCODE = '23514'; END IF;
                RETURN OLD;
            END $$;
            CREATE TRIGGER refuse_one_user BEFORE DELETE ON identity."Users"
            FOR EACH ROW EXECUTE FUNCTION identity.refuse_one_user();
            """;
        await h.Db.Database.ExecuteSqlRawAsync(fence, Ct);
        h.Clock.Advance(TimeSpan.FromDays(8));

        Assert.Equal(1, await h.RemoveDueAsync());

        Assert.False(await h.Db.Users.AnyAsync(u => u.Id == removable.Id, Ct));
        var stuck = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((refused.Id, (DateTimeOffset?)null, Start + TimeSpan.FromDays(8)), (stuck.UserId, stuck.StartedAt, stuck.StuckAt));
        Assert.Equal("The database refused the account removal (SQLSTATE 23514).", stuck.StuckCause);
        Assert.NotNull(await h.Service.PendingDueAtAsync(refused.Id, Ct));

        await h.Db.Database.ExecuteSqlRawAsync("""DROP TRIGGER refuse_one_user ON identity."Users";""", Ct);
        Assert.Equal(1, await h.RemoveDueAsync());
        Assert.Empty(await h.Db.Users.AsNoTracking().ToListAsync(Ct));
    }

    [Fact]
    public async Task A_due_request_whose_User_has_since_gained_a_grant_waits_pending_and_stuck_without_a_journal()
    {
        await using var h = await HarnessAsync();
        var user = await h.UserAsync("linked-later");
        await h.Service.RequestAsync(user.Id, Password, user.Email, Ct);
        var proof = new DriverProofReceipt
        {
            Id = Guid.NewGuid(), UserId = user.Id, CustomerId = 2002, Provenance = DataProvenance.Demo,
            VerifiedAt = Start, Authority = "controlled-synthetic",
        };
        h.Db.DriverProofReceipts.Add(proof);
        h.Db.DriverAuthorizationGrants.Add(new DriverAuthorizationGrant
        {
            Id = Guid.NewGuid(), UserId = user.Id, CustomerId = 2002, Provenance = DataProvenance.Demo,
            ProofReceiptId = proof.Id, ProofValid = true, PersonalConsentVersion = DriverAuthorizationPolicy.PersonalConsentVersion,
        });
        await h.Db.SaveChangesAsync(Ct);
        h.Clock.Advance(TimeSpan.FromDays(8));

        Assert.Equal(0, await h.RemoveDueAsync());

        // A grant holder is never removed directly: with ordinary startup's unavailable journal the
        // User-wide deletion can't start or be confirmed, so the request stays claimed and pending
        // and says why.
        Assert.True(await h.Db.Users.AnyAsync(u => u.Id == user.Id, Ct));
        var request = await h.Db.AccountDeletionRequests.AsNoTracking().SingleAsync(Ct);
        Assert.Equal(((DateTimeOffset?)(Start + TimeSpan.FromDays(8)), (DateTimeOffset?)(Start + TimeSpan.FromDays(8))),
            (request.StartedAt, request.StuckAt));
        Assert.Equal(AccountDeletionCleanup.JournalUnavailable, request.StuckCause);
        Assert.NotNull(await h.Service.PendingDueAtAsync(user.Id, Ct));
        Assert.Empty(await h.Db.DriverLifecycleOperations.AsNoTracking().ToListAsync(Ct));
    }

    private static async Task AssertNothingRecordedAsync(Harness h, Guid userId)
    {
        Assert.Empty(await h.Db.AccountDeletionRequests.AsNoTracking().ToListAsync(Ct));
        Assert.Null(await h.Service.PendingDueAtAsync(userId, Ct));
        Assert.All(await h.Db.RefreshTokens.AsNoTracking().Where(t => t.UserId == userId).ToListAsync(Ct),
            t => Assert.Null(t.RevokedAt));
    }

    private static KnownDevice Device(Guid userId) => new()
    {
        Id = Guid.NewGuid(), UserId = userId, TokenHash = Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"),
        CreatedAt = Start, LastSeenAt = Start, ExpiresAt = Start.AddDays(90),
    };

    [Fact]
    public async Task A_link_whose_request_is_removed_between_the_token_check_and_the_cancel_reports_it_carried_out()
    {
        var removal = new RequestRemovedBeforeCancel();
        await using var h = await HarnessAsync(removal);
        var user = await h.UserAsync("removed-mid-click");
        var link = await h.RequestAndReadLinkAsync(user);

        var outcome = await h.Service.CancelByLinkAsync(link.RequestId, link.Token, Ct);

        Assert.True(removal.Fired, "The cancelling update never ran, so the race was not exercised.");
        Assert.Equal(AccountDeletionLinkOutcome.AlreadyStarted, outcome);
        Assert.Empty(h.Emails.Sent);
    }

    [Fact]
    public void The_cancel_token_outlives_the_grace_period_so_a_late_link_reads_as_expired()
    {
        // Identity's token provider reads the wall clock, not the service's TimeProvider, so the
        // harness clock can't age a token: the margin is pinned here instead.
        var options = new AccountDeletionCancelTokenProviderOptions();

        Assert.True(options.TokenLifespan > AccountDeletionService.GracePeriod);
        Assert.Equal(AccountDeletionCancelTokenProvider.ProviderName, options.Name);
    }

    /// <summary>
    /// Deletes the request just before the first update that would cancel it executes, as the
    /// cleanup pass removing the account at that moment would.
    /// </summary>
    private sealed class RequestRemovedBeforeCancel : DbCommandInterceptor
    {
        public bool Fired { get; private set; }

        public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
            DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            if (!Fired && command.CommandText.Contains("UPDATE identity.\"AccountDeletionRequests\"", StringComparison.Ordinal)
                && command.CommandText.Contains("\"CancelledAt\"", StringComparison.Ordinal))
            {
                Fired = true;
                await using var delete = command.Connection!.CreateCommand();
                delete.Transaction = command.Transaction;
                delete.CommandText = "DELETE FROM identity.\"AccountDeletionRequests\"";
                await delete.ExecuteNonQueryAsync(cancellationToken);
            }
            return result;
        }
    }

    private async Task<Harness> HarnessAsync(params IInterceptor[] interceptors)
    {
        var options = await postgres.CreateOptionsAsync(Ct);
        await using (var setup = new AppDbContext(options))
        {
            await setup.Database.EnsureDeletedAsync(Ct);
            await setup.Database.MigrateAsync(Ct);
        }
        if (interceptors.Length > 0)
            options = postgres.WithInterceptors(options, interceptors);

        var services = new ServiceCollection();
        services.AddLogging();
        // The cancel-link token is a Data Protection token, as the other emailed links are.
        services.AddDataProtection();
        services.AddScoped(_ => new AppDbContext(options, new IRacingDataScope(DataProvenance.Demo)));
        services.AddIdentityCore<ApplicationUser>(o =>
        {
            o.Password.RequireDigit = false;
            o.Password.RequiredLength = 4;
            o.Password.RequireNonAlphanumeric = false;
            o.Password.RequireUppercase = false;
            o.User.RequireUniqueEmail = true;
        })
        .AddRoles<IdentityRole<Guid>>()
        .AddEntityFrameworkStores<AppDbContext>()
        .AddAccountDeletionCancelTokens();
        var provider = services.BuildServiceProvider();
        var scope = provider.CreateAsyncScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        foreach (var role in new[] { "Standard", "Admin" })
            Assert.True((await roles.CreateAsync(new IdentityRole<Guid>(role))).Succeeded);

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var clock = new SettableClock(Start);
        var tokens = new RefreshTokenStore(db, clock, NullLogger<RefreshTokenStore>.Instance);
        var devices = new KnownDeviceStore(db, clock, SignInThrottle.Defaults);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var emails = new FakeEmailSender();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["APP_BASE_URL"] = "https://test.apexracers.gg/" })
            .Build();
        return new Harness(provider, scope, db, users, clock, tokens, emails,
            new AccountDeletionService(db, users, tokens, devices, new ImmediateEmailQueue(emails), config, clock));
    }

    /// <summary>The request and token a delivered cancel link carries.</summary>
    private sealed record CancelLink(Guid RequestId, string Token);

    private sealed record Harness(
        ServiceProvider Provider,
        AsyncServiceScope Scope,
        AppDbContext Db,
        UserManager<ApplicationUser> Users,
        SettableClock Clock,
        RefreshTokenStore Tokens,
        FakeEmailSender Emails,
        AccountDeletionService Service) : IAsyncDisposable
    {
        /// <summary>Requests deletion, reads the link out of the email it sent, then forgets the
        /// email so a test can count only what follows.</summary>
        public async Task<CancelLink> RequestAndReadLinkAsync(ApplicationUser user)
        {
            Emails.Clear();
            await Service.RequestAsync(user.Id, Password, user.Email, Ct);
            var email = Assert.Single(Emails.Sent);
            Emails.Clear();
            return new CancelLink(
                Guid.Parse(EmailLinks.QueryValueFrom(email, "request")), EmailLinks.TokenFrom(email));
        }

        public async Task<ApplicationUser> UserAsync(string name, string role = "Standard")
        {
            var user = new ApplicationUser
            {
                Id = Guid.NewGuid(), DisplayName = name, UserName = $"{name}@example.test",
                Email = $"{name}@example.test", EmailConfirmed = true,
            };
            Assert.True((await Users.CreateAsync(user, Password)).Succeeded);
            Assert.True((await Users.AddToRoleAsync(user, role)).Succeeded);
            return user;
        }

        /// <summary>Runs the due pass with the adapters ordinary startup registers: no journal and no
        /// ownership proof, so only grantless accounts can be removed.</summary>
        public async Task<int> RemoveDueAsync()
        {
            var drivers = new DriverAuthorization(new DriverAuthorityStore(Db, Clock),
                new UnavailableDriverEnforcementJournal(), new UnavailableDriverOwnershipProof(), Clock);
            var progress = await new AccountDeletionCleanup(Db, drivers, Clock).RunAsync(new EvidenceCopyLifecycle(Db, Clock), Ct);
            Assert.Equal(0, progress.Started);
            return progress.Removed;
        }

        public async ValueTask DisposeAsync()
        {
            await Scope.DisposeAsync();
            await Provider.DisposeAsync();
        }
    }

    private sealed class SettableClock(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan by) => _now += by;
    }
}
