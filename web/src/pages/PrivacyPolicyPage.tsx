const sectionHeading = 'font-headline-md text-headline-md mb-3';
const body = 'font-body-lg text-body-lg text-on-surface-variant';
const list = `${body} list-disc pl-6 space-y-2 mt-3`;

export default function PrivacyPolicyPage() {
  return (
    <main className="max-w-3xl mx-auto px-6 py-12 text-on-surface">
      <h1 className="text-page-title text-on-surface mb-8">Privacy Policy</h1>

      <section className="mb-8">
        <h2 className={sectionHeading}>1. Information We Collect</h2>
        <p className={body}>We collect only what the service needs to work:</p>
        <ul className={list}>
          <li>
            <strong>Your account</strong> — your email address, your password (stored only as a
            salted hash), your display name, your theme choice, and the preview tier you pick in
            Settings.
          </li>
          <li>
            <strong>Your iRacing customer ID</strong>, if you link one. We record the ID you enter;
            we do not verify that it belongs to you, so it is only a label on your account and does
            not give you access to any driver&apos;s data.
          </li>
          <li>
            <strong>Telemetry.</strong> Telemetry uploads are not available at the moment: the
            service turns an upload away before reading the file, and keeps nothing from it. Laps
            you uploaded before uploads were turned off are still stored, but nothing reads or shows
            them, and they are deleted with your account (see section 6).
          </li>
          <li>
            <strong>What you do in the preview</strong> — the synthetic drivers you follow, and the
            percentile and recommendation results calculated for the preview&apos;s demo driver.
            These describe synthetic data, not your own racing.
          </li>
          <li>
            <strong>Sign-in security records</strong> — short-lived counts of failed sign-in
            attempts for your account and the network address they came from, and the browsers you
            have signed in from (see section 8). These exist so that someone guessing at your
            password cannot lock you out.
          </li>
        </ul>
      </section>

      <section className="mb-8">
        <h2 className={sectionHeading}>2. Information About Other Drivers</h2>
        <p className={body}>
          We do not collect any iRacing data about real drivers at the moment, and no page shows
          another driver&apos;s name, customer ID, results, or statistics. The series, schedule, car
          and track information we show comes from iRacing and is not about any driver.
        </p>
        <p className={`${body} mt-3`}>
          The race results, standings, leaderboards, and driver comparisons are available only as a
          preview, and only when it is switched on. The preview uses synthetic drivers and figures
          that we generate ourselves, and it is labelled as demo data on every page. None of it
          describes a real iRacing member.
        </p>
      </section>

      <section className="mb-8">
        <h2 className={sectionHeading}>3. How We Use Your Information</h2>
        <p className={body}>
          Your information is used solely to provide the ApexRacers service — signing you in and
          keeping your account secure, showing iRacing&apos;s series, schedule, car and track
          information, and running the preview described in section 2. We use your email address to
          send account messages: confirming your address, resetting your password, confirming an
          email change, and warning you when someone appears to be guessing at your password. We do
          not sell your information, and we do not use it for advertising.
        </p>
      </section>

      <section className="mb-8">
        <h2 className={sectionHeading}>4. Service Providers</h2>
        <p className={body}>
          We rely on the following services, and they receive information only to do this job for
          us:
        </p>
        <ul className={list}>
          <li>
            <strong>Microsoft Azure</strong> hosts the application and its database in the United
            States (West US 3). Azure Application Insights stores our request logs (see section 5),
            and Azure Communication Services delivers our emails, which means it receives your email
            address and the message we send you.
          </li>
          <li>
            <strong>iRacing</strong> is the source of the series, schedule, car and track
            information we show. Our servers do not send iRacing anything about you or any other
            driver. Car and track pictures in the catalog are loaded by your browser directly from
            iRacing&apos;s image server, so viewing them sends your IP address and browser details
            to iRacing, as visiting any website would.
          </li>
        </ul>
        <p className={`${body} mt-3`}>
          The site loads no other outside resources: its fonts are served by ApexRacers itself, and
          there are no third-party analytics, advertising, or tracking scripts.
        </p>
      </section>

      <section className="mb-8">
        <h2 className={sectionHeading}>5. Request Logs</h2>
        <p className={body}>
          Every request to ApexRacers is logged with the page or API address requested, the result,
          how long it took, and the IP address it came from. We use these logs to keep the service
          running and to investigate abuse. They are kept for 90 days and then deleted
          automatically. The emails we send are logged by subject only, never by recipient.
        </p>
      </section>

      <section className="mb-8">
        <h2 className={sectionHeading}>6. Data Retention and Deletion</h2>
        <p className={body}>
          We keep your account data for as long as your account exists. You can delete your account
          yourself in Settings, under Delete account, by entering your current password and typing
          your email address to confirm. If you can&apos;t do that, email us from your
          account&apos;s address at the address in section 9 and we start the deletion for you. A
          request we start for you works exactly as one you start yourself, including the email with
          the link that cancels it.
        </p>
        <p className={`${body} mt-3`}>
          A deletion request takes effect straight away: every session on every device is signed
          out, and nothing more is done with your data. For the next 7 days your account can still
          be recovered. We email you a link that cancels the deletion, which works until the 7 days
          end, and signing in during that time offers only to cancel it. Cancelling either way keeps
          your account exactly as it was, and we email you to confirm it. When the 7 days end, we
          delete your account and everything attached to it, except the pseudonymous records
          described below: your profile, your linked customer ID, your uploaded laps, the rivals you
          follow, your percentile and recommendation results, your sign-in sessions, the browsers
          recognised for your account, and your sign-in security records. Your email address can
          then be used to register a new account, and nothing from the old one carries over.
        </p>
        <p className={`${body} mt-3`}>
          Some information is not attached to your account, so deleting it does not remove it:
        </p>
        <ul className={list}>
          <li>
            We hold no iRacing race results or statistics about real drivers (see section 2), so
            there are none about you to keep.
          </li>
          <li>Request logs are deleted after 90 days (see section 5).</li>
          <li>
            Database backups are kept for 7 days, so deleted information can remain in a backup
            until it ages out.
          </li>
          <li>The pseudonymous records described below, which are kept for at least 10 years.</li>
        </ul>
        <p className={`${body} mt-3`}>
          <strong>Records that keep a deletion or withdrawal in force.</strong> When an account is
          deleted, or when permission to use a driver&apos;s data is withdrawn, a customer ID is
          unlinked, or proof that a customer ID belongs to someone is revoked, we keep a minimal
          record of that action. It lets us enforce the action, and it stops the action being undone
          if we ever restore a backup or an old copy of our data. When we release data about a
          driver — to an account, or in a summary we publish — we also keep a record of that
          release, so that a later withdrawal or deletion also covers what was already released.
        </p>
        <p className={`${body} mt-3`}>
          A record of an action holds the account ID and customer ID involved, the kind of action,
          when it happened, and our own internal references for it. A release record holds the
          account ID of whoever received it, if anyone, the account and customer IDs of the drivers
          whose data it included, the times, and a checksum of what was released, so we can later
          tell exactly what was sent; the checksum cannot be turned back into the data. They never
          contain a name, an email address, a lap, or any statistics. Each is a pseudonymous record:
          the whole record is encrypted, and it is stored under a name that cannot be turned back
          into an ID. Only the ApexRacers service can read them, and an administrator who is given
          temporary access for a specific purpose; the keys are kept in our secret store. They are
          never used to rebuild a deleted account or its data. They are kept in write-once storage
          for at least 10 years and cannot be deleted before then by anyone, including us — even
          when you ask us to delete your account.
        </p>
      </section>

      <section className="mb-8">
        <h2 className={sectionHeading}>7. Security</h2>
        <p className={body}>
          Passwords are stored as salted hashes and are never stored in plain text. Sign-in session
          tokens are stored on our side only as hashes. All data transmission occurs over HTTPS.
        </p>
      </section>

      <section className="mb-8">
        <h2 className={sectionHeading}>8. Cookies and Browser Storage</h2>
        <p className={body}>
          We set one cookie, and only when you sign in successfully. It holds a random identifier
          that means nothing outside this service — no name, no email address, and nothing about you
          or your browsing — and it lets us recognise a browser you have signed in from before, so
          that someone repeatedly guessing at your password from the same network cannot stop you
          signing in. It does not sign you in by itself, and it is not used for advertising,
          analytics, or tracking you across other sites. It lasts 90 days from your most recent
          sign-in, and clearing your browser&apos;s cookies removes it — you will simply be treated
          as a new browser the next time you sign in. Changing or resetting your password, or
          changing your email address, makes us forget every browser recognised for your account.
        </p>
        <p className={`${body} mt-3`}>
          The app also stores a few things in your browser rather than in a cookie. While you are
          signed in, it keeps your sign-in tokens in the browser&apos;s local database: one that
          lasts 15 minutes and one that lasts 7 days and keeps you signed in. Signing out removes
          them. It also remembers your theme, whether you collapsed the sidebar, and whether you
          turned alerts on. Two more entries support the controls for withdrawing permission to use
          a driver&apos;s data. One is a random value the app replaces whenever your sign-in session
          changes (including each page load and token refresh), when a withdrawal starts or
          finishes, and when following a shared driver fails; it tells your other open tabs to check
          again. The other, kept only while a withdrawal you have started is still being processed,
          is a note of that withdrawal, filed under your account ID, so it is not lost if you close
          the page. Neither holds a name, a customer ID, or any racing data. None of this is used
          for tracking.
        </p>
      </section>

      <section className="mb-8">
        <h2 className={sectionHeading}>9. Contact</h2>
        <p className={body}>
          For any privacy-related questions or data deletion requests, please contact us at{' '}
          <a
            href="mailto:privacy@apexracers.gg"
            className="text-primary underline hover:text-primary-fixed-dim transition-colors"
          >
            privacy@apexracers.gg
          </a>
          .
        </p>
      </section>

      <p className="font-body-sm text-body-sm text-on-surface-variant mt-12">
        Last updated: December 2026
      </p>
    </main>
  );
}
