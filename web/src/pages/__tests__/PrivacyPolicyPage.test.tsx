import { render, screen } from '@testing-library/react';
import { describe, it, expect } from 'vitest';
import PrivacyPolicyPage from '../PrivacyPolicyPage';

describe('PrivacyPolicyPage', () => {
  it('renders the heading and every policy section in order', () => {
    render(<PrivacyPolicyPage />);
    expect(screen.getByRole('heading', { level: 1, name: /privacy policy/i })).toBeInTheDocument();
    const sections = screen.getAllByRole('heading', { level: 2 }).map(h => h.textContent);
    expect(sections).toEqual([
      '1. Information We Collect',
      '2. Information About Other Drivers',
      '3. How We Use Your Information',
      '4. Service Providers',
      '5. Request Logs',
      '6. Data Retention and Deletion',
      '7. Security',
      '8. Cookies and Browser Storage',
      '9. Contact',
    ]);
  });

  it('names the processors that receive personal data instead of denying any transfer', () => {
    const { container } = render(<PrivacyPolicyPage />);
    const text = container.textContent ?? '';
    expect(text).not.toMatch(/do not sell, trade, or otherwise transfer/i);
    expect(text).toMatch(/Azure Communication Services/);
    expect(text).toMatch(/Application Insights/);
    expect(text).toMatch(/directly from iRacing/);
  });

  it('describes self-service deletion and its 7-day cancel-only window', () => {
    const { container } = render(<PrivacyPolicyPage />);
    const text = container.textContent ?? '';
    expect(text).not.toMatch(/no self-service option/i);
    expect(text).toMatch(/in Settings, under Delete account/);
    expect(text).toMatch(/current password and typing\s+your email address/);
    expect(text).toMatch(/every session on every device is signed\s+out/);
    expect(text).toMatch(/For the next 7 days your account can still\s+be recovered/);
    expect(text).toMatch(
      /We email you a link that cancels the deletion, which works until the 7 days\s+end/
    );
    expect(text).toMatch(/offers only to cancel it/);
    expect(text).toMatch(/we email you to confirm it/);
    expect(text).toMatch(/can then be used to\s+register a new account/);
  });

  it('says an emailed request starts the same deletion, cancel link included', () => {
    const { container } = render(<PrivacyPolicyPage />);
    const text = container.textContent ?? '';
    expect(text).toMatch(/email us from your\s+account's address/);
    expect(text).toMatch(/we start the deletion for you/);
    expect(text).toMatch(
      /exactly as\s+one you start yourself, including the email with the link that cancels it/
    );
  });

  it('states the retention periods that bound what deletion cannot reach', () => {
    const { container } = render(<PrivacyPolicyPage />);
    const text = container.textContent ?? '';
    expect(text).toMatch(/kept for 90 days/);
    expect(text).toMatch(/backups are kept for 7 days/i);
    expect(text).toMatch(/pseudonymous record/i);
    expect(text).toMatch(/at least 10 years/);
  });

  it('does not claim to show or fetch other drivers’ iRacing data', () => {
    const { container } = render(<PrivacyPolicyPage />);
    const text = container.textContent ?? '';
    expect(text).not.toMatch(/whether or not those drivers have an ApexRacers account/i);
    expect(text).not.toMatch(/we fetch that driver/i);
    expect(text).toMatch(/do not collect any iRacing data about real drivers/i);
    expect(text).toMatch(
      /no page shows another driver.s name, customer ID, results, or statistics/i
    );
    expect(text).toMatch(/preview uses synthetic drivers/i);
    expect(text).toMatch(/labelled as demo data on every page/i);
    expect(text).toMatch(/None of it describes a real iRacing member/i);
  });

  it('does not list iRacing as a recipient of driver lookups', () => {
    const { container } = render(<PrivacyPolicyPage />);
    const text = container.textContent ?? '';
    expect(text).not.toMatch(/request driver statistics from iRacing/i);
    expect(text).not.toMatch(/retrieving iRacing data/i);
    expect(text).toMatch(/do not send iRacing anything about you or any other driver/i);
  });

  it('describes telemetry uploads and the linked customer ID as they work today', () => {
    const { container } = render(<PrivacyPolicyPage />);
    const text = container.textContent ?? '';
    expect(text).not.toMatch(/air and track temperature/i);
    expect(text).not.toMatch(/check the name and ID against your linked account/i);
    expect(text).toMatch(/telemetry uploads are not available/i);
    expect(text).toMatch(
      /turns an upload away before reading the file, and keeps nothing from it/i
    );
    expect(text).toMatch(/they are deleted with your account/i);
    expect(text).toMatch(/we do not verify that it belongs to you/i);
    expect(text).toMatch(/does not give you access to any driver.s data/i);
    expect(text).toMatch(/the synthetic drivers you follow/i);
  });

  it('lists only retained data that the service actually holds', () => {
    const { container } = render(<PrivacyPolicyPage />);
    const text = container.textContent ?? '';
    expect(text).not.toMatch(/follow your customer ID as a rival keep that entry/i);
    expect(text).not.toMatch(/Copies of iRacing statistics we looked up/i);
    expect(text).toMatch(/hold no iRacing race results or statistics about real drivers/i);
  });

  it('discloses the browser storage the driver-privacy controls use', () => {
    const { container } = render(<PrivacyPolicyPage />);
    const text = container.textContent ?? '';
    expect(text).toMatch(/withdrawal you have started/i);
    expect(text).toMatch(/other open tabs/i);
    expect(text).toMatch(/whether you turned alerts on/i);
    expect(text).toMatch(/filed under your account ID/i);
    expect(text).toMatch(/Neither holds a name, a customer ID, or any racing data/i);
  });

  it('does not claim account deletion removes every trace of the linked customer ID', () => {
    const { container } = render(<PrivacyPolicyPage />);
    const text = container.textContent ?? '';
    expect(text).toMatch(/everything attached to it, except the pseudonymous records/i);
  });
});
