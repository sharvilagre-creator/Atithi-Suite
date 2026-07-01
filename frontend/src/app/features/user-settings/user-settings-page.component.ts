import { CommonModule } from '@angular/common';
import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { finalize } from 'rxjs/operators';
import { AuthService } from '../../core/auth/auth.service';
import type {
  ContactChangeRequestResponse,
  UpdateNotificationPreferenceGroupRequest,
  UserSettingsHotelOption,
  UserSettingsLoginActivity,
  UserSettingsNotificationGroup,
  UserSettingsOverview,
  UserSettingsSession,
} from '../../core/models/user-settings.model';
import { UserSettingsService } from '../../core/services/user-settings.service';
import { TranslationService } from '../../core/services/translation.service';
import { bindShellTabStrip } from '../../shared/components/shell-tab-strip-binding';
import { ShellTabStripService } from '../../shared/components/shell-tab-strip.service';

type SettingsTab = 'profile' | 'security' | 'preferences' | 'notifications' | 'activity';
type ContactType = 'Email' | 'Mobile';

interface TabItem {
  id: SettingsTab;
  label: string;
}

@Component({
  selector: 'app-user-settings-page',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <section class="mainTable-right user-settings-surface">
      <section class="legacy-client-title-row settings-title-row">
        <h3>{{ t('settings.title', 'User Settings') }}</h3>
        <span>{{ profileName() }}</span>
      </section>

      @if (settings(); as model) {
        <section class="settings-summary-grid">
          <article class="settings-metric">
            <span>{{ t('settings.metric.role', 'Role') }}</span>
            <strong>{{ model.profile.roles.join(', ') || model.profile.userType }}</strong>
          </article>
          <article class="settings-metric">
            <span>{{ t('settings.metric.hotel', 'Property') }}</span>
            <strong>{{ model.profile.primaryHotelName || '-' }}</strong>
          </article>
          <article class="settings-metric">
            <span>{{ t('settings.metric.failedLogins', 'Failed Logins') }}</span>
            <strong>{{ model.activitySummary.recentFailedLoginCount }}</strong>
          </article>
          <article class="settings-metric">
            <span>{{ t('settings.metric.sessions', 'Active Sessions') }}</span>
            <strong>{{ model.activitySummary.activeSessionCount }}</strong>
          </article>
        </section>
      }

      <section class="legacy-client-panel settings-panel">
        @if (loading()) {
          <section class="settings-loading">
            <span></span><span></span><span></span>
          </section>
        } @else if (settings(); as model) {
          @if (toast()) {
            <section class="settings-toast">{{ toast() }}</section>
          }
          @if (error()) {
            <section class="settings-error">{{ error() }}</section>
          }

          @switch (activeTab()) {
            @case ('profile') {
              <section class="settings-grid">
                <form class="settings-card settings-form" [formGroup]="profileForm" (ngSubmit)="saveProfile()">
                  <header>
                    <h4>{{ t('settings.profile.title', 'Profile Details') }}</h4>
                    <button type="submit" [disabled]="savingProfile() || profileForm.invalid">
                      {{ savingProfile() ? t('common.saving', 'Saving...') : t('common.save', 'Save') }}
                    </button>
                  </header>

                  <label>
                    <span>{{ t('settings.profile.fullName', 'Full name') }}</span>
                    <input formControlName="fullName" maxlength="150" />
                  </label>

                  <label>
                    <span>{{ t('settings.profile.profileImageUrl', 'Profile photo URL') }}</span>
                    <input formControlName="profileImageUrl" />
                  </label>

                  <section class="settings-readonly-grid">
                    <label>
                      <span>{{ t('settings.profile.username', 'Username') }}</span>
                      <input [value]="model.profile.userName || '-'" readonly />
                    </label>
                    <label>
                      <span>{{ t('settings.profile.userType', 'User type') }}</span>
                      <input [value]="model.profile.userType" readonly />
                    </label>
                    <label>
                      <span>{{ t('settings.profile.role', 'Role') }}</span>
                      <input [value]="model.profile.roles.join(', ') || '-'" readonly />
                    </label>
                    <label>
                      <span>{{ t('settings.profile.property', 'Property') }}</span>
                      <input [value]="model.profile.primaryHotelName || '-'" readonly />
                    </label>
                    <label>
                      <span>{{ t('settings.profile.department', 'Department') }}</span>
                      <input [value]="model.profile.departmentName || '-'" readonly />
                    </label>
                    <label>
                      <span>{{ t('settings.profile.designation', 'Designation') }}</span>
                      <input [value]="model.profile.designation || '-'" readonly />
                    </label>
                  </section>
                </form>

                <section class="settings-card contact-card">
                  <header>
                    <h4>{{ t('settings.profile.contact', 'Contact Details') }}</h4>
                  </header>

                  <section class="contact-current">
                    <article>
                      <span>{{ t('settings.profile.email', 'Email ID') }}</span>
                      <strong>{{ model.profile.email || '-' }}</strong>
                      <em [class.verified]="model.profile.emailConfirmed">{{ verifiedLabel(model.profile.emailConfirmed) }}</em>
                      @if (model.profile.pendingEmail) {
                        <small>{{ t('settings.profile.pendingEmail', 'Pending') }}: {{ model.profile.pendingEmail }}</small>
                      }
                    </article>
                    <article>
                      <span>{{ t('settings.profile.mobile', 'Mobile number') }}</span>
                      <strong>{{ model.profile.mobileNumber || '-' }}</strong>
                      <em [class.verified]="model.profile.mobileConfirmed">{{ verifiedLabel(model.profile.mobileConfirmed) }}</em>
                      @if (model.profile.pendingMobileNumber) {
                        <small>{{ t('settings.profile.pendingMobile', 'Pending') }}: {{ model.profile.pendingMobileNumber }}</small>
                      }
                    </article>
                  </section>

                  <form class="contact-change" [formGroup]="emailForm" (ngSubmit)="requestContactChange('Email')">
                    <label>
                      <span>{{ t('settings.profile.newEmail', 'New email') }}</span>
                      <input type="email" formControlName="newValue" />
                    </label>
                    <button type="submit" [disabled]="savingContact() || emailForm.invalid">{{ t('settings.profile.requestEmail', 'Request OTP') }}</button>
                  </form>

                  <form class="contact-change" [formGroup]="mobileForm" (ngSubmit)="requestContactChange('Mobile')">
                    <label>
                      <span>{{ t('settings.profile.newMobile', 'New mobile') }}</span>
                      <input type="tel" formControlName="newValue" />
                    </label>
                    <label>
                      <span>{{ t('settings.profile.delivery', 'Delivery') }}</span>
                      <select formControlName="deliveryChannel">
                        <option value="SMS">SMS</option>
                        <option value="WhatsApp">WhatsApp</option>
                      </select>
                    </label>
                    <button type="submit" [disabled]="savingContact() || mobileForm.invalid">{{ t('settings.profile.requestMobile', 'Request OTP') }}</button>
                  </form>

                  @if (pendingContact(); as pending) {
                    <form class="verify-box" [formGroup]="verifyForm" (ngSubmit)="verifyContactChange()">
                      <strong>{{ pending.contactType }} {{ pending.maskedValue }}</strong>
                      <input formControlName="code" maxlength="6" inputmode="numeric" />
                      <button type="submit" [disabled]="savingContact() || verifyForm.invalid">{{ t('settings.profile.verify', 'Verify') }}</button>
                      <button type="button" class="secondary" (click)="cancelContactChange(pending)" [disabled]="savingContact()">{{ t('common.cancel', 'Cancel') }}</button>
                      @if (pending.developmentCode) {
                        <small>{{ t('settings.profile.devCode', 'Development code') }}: {{ pending.developmentCode }}</small>
                      }
                    </form>
                  }
                </section>
              </section>
            }

            @case ('security') {
              <section class="settings-grid">
                <form class="settings-card settings-form" [formGroup]="passwordForm" (ngSubmit)="changePassword()">
                  <header>
                    <h4>{{ t('settings.security.password', 'Change Password') }}</h4>
                    <button type="submit" [disabled]="changingPassword() || passwordForm.invalid || !passwordMatches() || !passwordStrong()">
                      {{ changingPassword() ? t('common.saving', 'Saving...') : t('settings.security.change', 'Change') }}
                    </button>
                  </header>
                  <label>
                    <span>{{ t('settings.security.currentPassword', 'Current password') }}</span>
                    <input type="password" formControlName="currentPassword" autocomplete="current-password" />
                  </label>
                  <label>
                    <span>{{ t('settings.security.newPassword', 'New password') }}</span>
                    <input type="password" formControlName="newPassword" autocomplete="new-password" />
                  </label>
                  <label>
                    <span>{{ t('settings.security.confirmPassword', 'Confirm new password') }}</span>
                    <input type="password" formControlName="confirmNewPassword" autocomplete="new-password" />
                  </label>
                  <section class="password-rules">
                    @for (rule of passwordRules(); track rule.label) {
                      <span [class.ok]="rule.ok">{{ rule.label }}</span>
                    }
                  </section>
                </form>

                <section class="settings-card security-summary">
                  <header>
                    <h4>{{ t('settings.security.summary', 'Security Summary') }}</h4>
                  </header>
                  <dl>
                    <div>
                      <dt>{{ t('settings.security.lastChanged', 'Last password changed') }}</dt>
                      <dd>{{ formatDate(model.security.passwordChangedOnUtc) }}</dd>
                    </div>
                    <div>
                      <dt>{{ t('settings.security.lastLogin', 'Last login') }}</dt>
                      <dd>{{ formatDate(model.security.lastLoginOnUtc) }}</dd>
                    </div>
                    <div>
                      <dt>{{ t('settings.security.lastDevice', 'Last device') }}</dt>
                      <dd>{{ model.security.lastLoginDeviceSummary || '-' }}</dd>
                    </div>
                    <div>
                      <dt>{{ t('settings.security.lastIp', 'Last IP') }}</dt>
                      <dd>{{ model.security.lastLoginIpSummary || '-' }}</dd>
                    </div>
                    <div>
                      <dt>{{ t('settings.security.mfa', 'Two-factor authentication') }}</dt>
                      <dd>{{ model.security.isMfaEnabled ? t('common.enabled', 'Enabled') : t('common.disabled', 'Disabled') }}</dd>
                    </div>
                    <div>
                      <dt>{{ t('settings.security.failedAttempts', 'Failed attempts') }}</dt>
                      <dd>{{ model.security.accessFailedCount }}</dd>
                    </div>
                  </dl>
                </section>
              </section>
            }

            @case ('preferences') {
              <form class="settings-card settings-form preferences-form" [formGroup]="preferencesForm" (ngSubmit)="savePreferences()">
                <header>
                  <h4>{{ t('settings.preferences.title', 'Preferences') }}</h4>
                  <button type="submit" [disabled]="savingPreferences() || preferencesForm.invalid">
                    {{ savingPreferences() ? t('common.saving', 'Saving...') : t('common.save', 'Save') }}
                  </button>
                </header>
                <section class="settings-form-grid">
                  <label>
                    <span>{{ t('settings.preferences.language', 'Default language') }}</span>
                    <select formControlName="languageCode">
                      <option value="en-IN">English</option>
                      <option value="mr-IN">मराठी</option>
                    </select>
                  </label>
                  <label>
                    <span>{{ t('settings.preferences.dateFormat', 'Date format') }}</span>
                    <select formControlName="dateFormat">
                      <option value="dd-MM-yyyy">dd-MM-yyyy</option>
                      <option value="yyyy-MM-dd">yyyy-MM-dd</option>
                      <option value="dd/MM/yyyy">dd/MM/yyyy</option>
                    </select>
                  </label>
                  <label>
                    <span>{{ t('settings.preferences.timeFormat', 'Time format') }}</span>
                    <select formControlName="timeFormat">
                      <option value="12-hour">12-hour</option>
                      <option value="24-hour">24-hour</option>
                    </select>
                  </label>
                  <label>
                    <span>{{ t('settings.preferences.theme', 'Theme') }}</span>
                    <select formControlName="theme">
                      <option value="System">System</option>
                      <option value="Light">Light</option>
                      <option value="Dark">Dark</option>
                    </select>
                  </label>
                  <label>
                    <span>{{ t('settings.preferences.defaultLanding', 'Default screen') }}</span>
                    <select formControlName="defaultLandingPage">
                      <option [ngValue]="null">Default</option>
                      @for (option of model.preferences.landingPageOptions; track option.key) {
                        <option [value]="option.key">{{ option.label }}</option>
                      }
                    </select>
                  </label>
                  <label>
                    <span>{{ t('settings.preferences.rowsPerPage', 'Rows per page') }}</span>
                    <input type="number" formControlName="rowsPerPage" min="1" max="100" step="1" inputmode="numeric" />
                  </label>
                  @if (canConfigureDefaultHotels(model)) {
                    <section class="hotel-scope-field">
                      <span>{{ t('settings.preferences.defaultHotels', 'Default hotel') }}</span>
                      <button type="button" class="hotel-scope-trigger" (click)="toggleHotelScopeDropdown()" [attr.aria-expanded]="hotelScopeOpen()">
                        {{ defaultHotelSummary(model.preferences.hotelOptions) }}
                      </button>
                      @if (hotelScopeOpen()) {
                        <section class="hotel-scope-menu">
                          @if (model.preferences.hotelOptions.length > 0) {
                            @for (hotel of model.preferences.hotelOptions; track hotel.hotelId) {
                              <label class="hotel-scope-option">
                                <input
                                  type="checkbox"
                                  [checked]="isDefaultHotelSelected(hotel.hotelId, model.preferences.hotelOptions)"
                                  [disabled]="isOnlyDefaultHotelSelected(hotel.hotelId, model.preferences.hotelOptions)"
                                  (change)="toggleDefaultHotel(hotel.hotelId, $any($event.target).checked, model.preferences.hotelOptions)"
                                />
                                <span>{{ hotel.hotelName }}</span>
                              </label>
                            }
                          } @else {
                            <p class="hotel-scope-empty">{{ t('settings.preferences.noAssignedHotels', 'No assigned hotels available') }}</p>
                          }
                        </section>
                      }
                    </section>
                  }
                </section>
              </form>
            }

            @case ('notifications') {
              <section class="notification-list">
                @for (group of model.notificationGroups; track group.groupCode) {
                  <article class="settings-card notification-card">
                    <header>
                      <h4>{{ group.displayName }}</h4>
                      @if (group.isRequired) {
                        <span>{{ t('settings.notifications.required', 'Required') }}</span>
                      }
                    </header>
                    <section class="notification-switches">
                      <label><input type="checkbox" [checked]="group.allowInApp" (change)="saveNotification(group, { allowInApp: $any($event.target).checked })" /> In-app</label>
                      <label><input type="checkbox" [checked]="group.allowPush" (change)="saveNotification(group, { allowPush: $any($event.target).checked })" /> Push</label>
                      <label><input type="checkbox" [checked]="group.allowEmail" (change)="saveNotification(group, { allowEmail: $any($event.target).checked })" /> Email</label>
                      <label><input type="checkbox" [checked]="group.allowSms" (change)="saveNotification(group, { allowSms: $any($event.target).checked })" /> SMS</label>
                      <label><input type="checkbox" [checked]="group.allowWhatsApp" (change)="saveNotification(group, { allowWhatsApp: $any($event.target).checked })" /> WhatsApp</label>
                      <label><input type="checkbox" [checked]="group.isMuted" (change)="saveNotification(group, { isMuted: $any($event.target).checked })" /> {{ t('settings.notifications.muted', 'Muted') }}</label>
                    </section>
                  </article>
                }
              </section>
            }

            @case ('activity') {
              <section class="settings-grid activity-grid">
                <section class="settings-card activity-card">
                  <header>
                    <h4>{{ t('settings.activity.loginHistory', 'Login History') }}</h4>
                    <button type="button" class="secondary" (click)="loadActivity()">{{ t('common.refresh', 'Refresh') }}</button>
                  </header>
                  <section class="settings-table">
                    <table>
                      <thead>
                        <tr>
                          <th>{{ t('settings.activity.when', 'When') }}</th>
                          <th>{{ t('settings.activity.type', 'Type') }}</th>
                          <th>{{ t('settings.activity.status', 'Status') }}</th>
                          <th>{{ t('settings.activity.ip', 'IP') }}</th>
                        </tr>
                      </thead>
                      <tbody>
                        @for (row of loginHistory(); track row.id) {
                          <tr>
                            <td>{{ formatDate(row.createdOnUtc) }}</td>
                            <td>{{ row.loginType }}</td>
                            <td><span class="status-pill" [class.success]="row.loginStatus === 'Success'">{{ row.loginStatus }}</span></td>
                            <td>{{ row.ipAddress || '-' }}</td>
                          </tr>
                        } @empty {
                          <tr><td colspan="4">{{ t('common.noRecords', 'No records found') }}</td></tr>
                        }
                      </tbody>
                    </table>
                  </section>
                </section>

                <section class="settings-card activity-card">
                  <header>
                    <h4>{{ t('settings.activity.sessions', 'Sessions') }}</h4>
                  </header>
                  <section class="settings-table">
                    <table>
                      <thead>
                        <tr>
                          <th>{{ t('settings.activity.started', 'Started') }}</th>
                          <th>{{ t('settings.activity.device', 'Device') }}</th>
                          <th>{{ t('settings.activity.status', 'Status') }}</th>
                          <th>{{ t('settings.activity.action', 'Action') }}</th>
                        </tr>
                      </thead>
                      <tbody>
                        @for (row of sessions(); track row.sessionId) {
                          <tr>
                            <td>{{ formatDate(row.startedOnUtc) }}</td>
                            <td>{{ row.deviceId || row.ipAddress || '-' }}</td>
                            <td><span class="status-pill" [class.success]="row.status === 'Active'">{{ row.isCurrent ? t('settings.activity.current', 'Current') : row.status }}</span></td>
                            <td>
                              <button type="button" class="table-action" (click)="revokeSession(row)" [disabled]="row.isCurrent || row.status !== 'Active' || revokingSessionId() === row.sessionId">
                                {{ t('settings.activity.revoke', 'Revoke') }}
                              </button>
                            </td>
                          </tr>
                        } @empty {
                          <tr><td colspan="4">{{ t('common.noRecords', 'No records found') }}</td></tr>
                        }
                      </tbody>
                    </table>
                  </section>
                </section>
              </section>
            }
          }
        } @else {
          <section class="settings-empty settings-empty-state">
            <strong>{{ t('settings.empty', 'Settings unavailable') }}</strong>
            @if (error()) {
              <span>{{ error() }}</span>
            }
            <button type="button" (click)="loadOverview()">
              {{ t('common.retry', 'Retry') }}
            </button>
          </section>
        }
      </section>
    </section>
  `,
  styleUrl: './user-settings-page.component.scss',
})
export class UserSettingsPageComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly service = inject(UserSettingsService);
  private readonly auth = inject(AuthService);
  private readonly translations = inject(TranslationService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly shellTabStrip = inject(ShellTabStripService);

  readonly settings = signal<UserSettingsOverview | null>(null);
  readonly loading = signal(false);
  readonly savingProfile = signal(false);
  readonly savingContact = signal(false);
  readonly savingPreferences = signal(false);
  readonly changingPassword = signal(false);
  readonly activeTab = signal<SettingsTab>('profile');
  readonly toast = signal<string | null>(null);
  readonly error = signal<string | null>(null);
  readonly pendingContact = signal<ContactChangeRequestResponse | null>(null);
  readonly loginHistory = signal<UserSettingsLoginActivity[]>([]);
  readonly sessions = signal<UserSettingsSession[]>([]);
  readonly revokingSessionId = signal<string | null>(null);
  readonly hotelScopeOpen = signal(false);

  readonly tabs: TabItem[] = [
    { id: 'profile', label: this.t('settings.tabs.profile', 'Profile') },
    { id: 'security', label: this.t('settings.tabs.security', 'Security') },
    { id: 'preferences', label: this.t('settings.tabs.preferences', 'Preferences') },
    { id: 'notifications', label: this.t('settings.tabs.notifications', 'Notifications') },
    { id: 'activity', label: this.t('settings.tabs.activity', 'Activity') },
  ];

  readonly profileForm = this.fb.group({
    fullName: ['', [Validators.required, Validators.maxLength(150)]],
    profileImageUrl: [''],
  });

  readonly emailForm = this.fb.group({
    newValue: ['', [Validators.required, Validators.email]],
  });

  readonly mobileForm = this.fb.group({
    newValue: ['', [Validators.required, Validators.minLength(10), Validators.maxLength(16)]],
    deliveryChannel: ['SMS'],
  });

  readonly verifyForm = this.fb.group({
    code: ['', [Validators.required, Validators.pattern(/^[0-9]{6}$/)]],
  });

  readonly passwordForm = this.fb.group({
    currentPassword: ['', Validators.required],
    newPassword: ['', [Validators.required, Validators.minLength(10)]],
    confirmNewPassword: ['', Validators.required],
  });

  readonly preferencesForm = this.fb.group({
    languageCode: ['en-IN', Validators.required],
    dateFormat: ['dd-MM-yyyy', Validators.required],
    timeFormat: ['12-hour', Validators.required],
    theme: ['System', Validators.required],
    defaultLandingPage: [null as string | null],
    rowsPerPage: [20, [Validators.required, Validators.min(1), Validators.max(100), Validators.pattern(/^[0-9]+$/)]],
    defaultHotelIds: [[] as string[]],
  });

  readonly profileName = computed(() => this.settings()?.profile.fullName || this.auth.currentUser()?.name || 'User');

  passwordMatches() {
    const value = this.passwordForm.getRawValue();
    return value.newPassword === value.confirmNewPassword;
  }

  passwordStrong() {
    return isStrongPassword(this.passwordForm.controls.newPassword.value ?? '');
  }

  passwordRules() {
    const value = this.passwordForm.controls.newPassword.value ?? '';
    return [
      { label: this.t('settings.security.ruleLength', '10+ chars'), ok: value.length >= 10 },
      { label: this.t('settings.security.ruleUpper', 'Uppercase'), ok: /[A-Z]/.test(value) },
      { label: this.t('settings.security.ruleLower', 'Lowercase'), ok: /[a-z]/.test(value) },
      { label: this.t('settings.security.ruleNumber', 'Number'), ok: /[0-9]/.test(value) },
      { label: this.t('settings.security.ruleSpecial', 'Special'), ok: /[^A-Za-z0-9]/.test(value) },
    ];
  }

  constructor() {
    bindShellTabStrip({
      destroyRef: this.destroyRef,
      shellTabStrip: this.shellTabStrip,
      tabs: () => this.tabs,
      tabId: tab => `user-settings-${tab.id}`,
      tabLabel: tab => tab.label,
      isActive: tab => this.activeTab() === tab.id,
      select: tab => this.setActiveTab(tab.id),
    });
  }

  ngOnInit() {
    this.loadOverview();
  }

  setActiveTab(tab: SettingsTab) {
    this.activeTab.set(tab);
    this.error.set(null);
    if (tab === 'activity' && this.loginHistory().length === 0 && this.sessions().length === 0) {
      this.loadActivity();
    }
  }

  loadOverview() {
    this.loading.set(true);
    this.error.set(null);
    this.service.getOverview().pipe(finalize(() => this.loading.set(false))).subscribe({
      next: result => {
        this.settings.set(result);
        this.patchForms(result);
      },
      error: err => this.error.set(readError(err)),
    });
  }

  saveProfile() {
    const model = this.settings();
    if (!model || this.profileForm.invalid) return;
    this.savingProfile.set(true);
    this.error.set(null);
    const value = this.profileForm.getRawValue();
    this.service.updateProfile({
      fullName: value.fullName ?? '',
      profileImageUrl: value.profileImageUrl || null,
      rowVersion: model.profile.rowVersion,
    }).pipe(finalize(() => this.savingProfile.set(false))).subscribe({
      next: profile => {
        this.settings.update(current => current ? { ...current, profile } : current);
        this.toast.set(this.t('settings.profile.saved', 'Profile saved'));
        this.auth.loadMe().subscribe({ error: () => undefined });
      },
      error: err => this.error.set(readError(err)),
    });
  }

  requestContactChange(contactType: ContactType) {
    const form = contactType === 'Email' ? this.emailForm : this.mobileForm;
    if (form.invalid) return;
    this.savingContact.set(true);
    this.error.set(null);
    this.service.requestContactChange({
      contactType,
      newValue: form.controls.newValue.value ?? '',
      deliveryChannel: contactType === 'Email' ? 'Email' : (this.mobileForm.controls.deliveryChannel.value as 'SMS' | 'WhatsApp'),
    }).pipe(finalize(() => this.savingContact.set(false))).subscribe({
      next: response => {
        this.pendingContact.set(response);
        this.toast.set(this.t('settings.profile.otpQueued', 'OTP queued'));
      },
      error: err => this.error.set(readError(err)),
    });
  }

  verifyContactChange() {
    const pending = this.pendingContact();
    if (!pending || this.verifyForm.invalid) return;
    this.savingContact.set(true);
    this.error.set(null);
    this.service.verifyContactChange(pending.verificationId, { code: this.verifyForm.controls.code.value ?? '' })
      .pipe(finalize(() => this.savingContact.set(false)))
      .subscribe({
        next: response => {
          this.settings.update(current => current ? { ...current, profile: response.profile } : current);
          this.pendingContact.set(null);
          this.verifyForm.reset();
          this.toast.set(this.t('settings.profile.verified', 'Contact verified'));
          this.auth.loadMe().subscribe({ error: () => undefined });
        },
        error: err => this.error.set(readError(err)),
      });
  }

  cancelContactChange(pending: ContactChangeRequestResponse) {
    this.savingContact.set(true);
    this.service.cancelContactChange(pending.verificationId)
      .pipe(finalize(() => this.savingContact.set(false)))
      .subscribe({
        next: () => {
          this.pendingContact.set(null);
          this.toast.set(this.t('settings.profile.cancelled', 'Request cancelled'));
          this.loadOverview();
        },
        error: err => this.error.set(readError(err)),
      });
  }

  changePassword() {
    if (this.passwordForm.invalid || !this.passwordMatches() || !this.passwordStrong()) return;
    this.changingPassword.set(true);
    this.error.set(null);
    const value = this.passwordForm.getRawValue();
    this.service.changePassword({
      currentPassword: value.currentPassword ?? '',
      newPassword: value.newPassword ?? '',
    }).pipe(finalize(() => this.changingPassword.set(false))).subscribe({
      next: () => {
        this.passwordForm.reset();
        this.toast.set(this.t('settings.security.changed', 'Password changed'));
        this.refreshSecurity();
      },
      error: err => this.error.set(readError(err)),
    });
  }

  savePreferences() {
    const model = this.settings();
    if (!model || this.preferencesForm.invalid) return;
    this.savingPreferences.set(true);
    this.error.set(null);
    const value = this.preferencesForm.getRawValue();
    this.service.savePreferences({
      languageCode: value.languageCode ?? 'en-IN',
      dateFormat: value.dateFormat ?? 'dd-MM-yyyy',
      timeFormat: value.timeFormat ?? '12-hour',
      theme: value.theme ?? 'System',
      defaultLandingPage: value.defaultLandingPage,
      rowsPerPage: Number(value.rowsPerPage) || 20,
      defaultHotelIds: this.canConfigureDefaultHotels(model) ? value.defaultHotelIds ?? [] : [],
      rowVersion: model.preferences.rowVersion,
    }).pipe(finalize(() => this.savingPreferences.set(false))).subscribe({
      next: preferences => {
        this.settings.update(current => current ? { ...current, preferences } : current);
        this.toast.set(this.t('settings.preferences.saved', 'Preferences saved'));
      },
      error: err => this.error.set(readError(err)),
    });
  }

  saveNotification(group: UserSettingsNotificationGroup, patch: Partial<UpdateNotificationPreferenceGroupRequest>) {
    const request: UpdateNotificationPreferenceGroupRequest = {
      allowInApp: group.allowInApp,
      allowPush: group.allowPush,
      allowEmail: group.allowEmail,
      allowSms: group.allowSms,
      allowWhatsApp: group.allowWhatsApp,
      isMuted: group.isMuted,
      mutedUntilUtc: group.mutedUntilUtc ?? null,
      preferredLanguageCode: group.preferredLanguageCode,
      ...patch,
    };

    this.service.saveNotificationPreferenceGroup(group.groupCode, request).subscribe({
      next: saved => {
        this.settings.update(current => current ? {
          ...current,
          notificationGroups: current.notificationGroups.map(item => item.groupCode === saved.groupCode ? saved : item),
        } : current);
        this.toast.set(this.t('settings.notifications.saved', 'Notification preferences saved'));
      },
      error: err => this.error.set(readError(err)),
    });
  }

  loadActivity() {
    this.service.getLoginHistory({ pageNumber: 1, pageSize: 10 }).subscribe({
      next: result => this.loginHistory.set(result.items),
      error: err => this.error.set(readError(err)),
    });
    this.service.getSessions({ pageNumber: 1, pageSize: 10 }).subscribe({
      next: result => this.sessions.set(result.items),
      error: err => this.error.set(readError(err)),
    });
  }

  revokeSession(session: UserSettingsSession) {
    this.revokingSessionId.set(session.sessionId);
    this.service.revokeSession(session.sessionId, { reason: 'Revoked from user settings.' })
      .pipe(finalize(() => this.revokingSessionId.set(null)))
      .subscribe({
        next: () => {
          this.toast.set(this.t('settings.activity.revoked', 'Session revoked'));
          this.loadActivity();
        },
        error: err => this.error.set(readError(err)),
      });
  }

  verifiedLabel(isVerified: boolean) {
    return isVerified ? this.t('settings.profile.verifiedLabel', 'Verified') : this.t('settings.profile.unverifiedLabel', 'Unverified');
  }

  formatDate(value?: string | null) {
    if (!value) return '-';
    return new Intl.DateTimeFormat(undefined, {
      year: 'numeric',
      month: 'short',
      day: '2-digit',
      hour: '2-digit',
      minute: '2-digit',
    }).format(new Date(value));
  }

  t(key: string, fallback: string) {
    return this.translations.translateOrDefault(key, fallback);
  }

  canConfigureDefaultHotels(model: UserSettingsOverview) {
    return model.profile.userType?.toLowerCase() === 'superadmin' ||
      model.profile.roleCodes.some(roleCode => roleCode.toUpperCase() === 'SUPER_ADMIN');
  }

  toggleHotelScopeDropdown() {
    this.hotelScopeOpen.update(open => !open);
  }

  isDefaultHotelSelected(hotelId: string, hotelOptions: readonly UserSettingsHotelOption[]) {
    return this.effectiveDefaultHotelIds(hotelOptions).includes(hotelId);
  }

  isOnlyDefaultHotelSelected(hotelId: string, hotelOptions: readonly UserSettingsHotelOption[]) {
    const effective = this.effectiveDefaultHotelIds(hotelOptions);
    return effective.length === 1 && effective.includes(hotelId);
  }

  toggleDefaultHotel(hotelId: string, selected: boolean, hotelOptions: readonly UserSettingsHotelOption[]) {
    const optionIds = this.hotelOptionIds(hotelOptions);
    const current = this.effectiveDefaultHotelIds(hotelOptions);
    const next = selected
      ? Array.from(new Set([...current, hotelId]))
      : current.filter(value => value !== hotelId);

    if (optionIds.length > 0 && next.length === 0) {
      return;
    }

    this.preferencesForm.controls.defaultHotelIds.setValue(next.length === optionIds.length ? [] : next);
    this.preferencesForm.controls.defaultHotelIds.markAsDirty();
  }

  defaultHotelSummary(hotelOptions: readonly UserSettingsHotelOption[]) {
    const selectedIds = this.preferencesForm.controls.defaultHotelIds.value ?? [];
    if (!selectedIds.length) {
      return this.t('settings.preferences.allAssignedHotels', 'All assigned hotels');
    }

    const selectedNames = hotelOptions
      .filter(hotel => selectedIds.includes(hotel.hotelId))
      .map(hotel => hotel.hotelName);
    if (selectedNames.length <= 2) {
      return selectedNames.join(', ') || this.t('settings.preferences.allAssignedHotels', 'All assigned hotels');
    }

    return this.t('settings.preferences.selectedHotels', 'Selected hotels') + ` (${selectedNames.length})`;
  }

  private patchForms(model: UserSettingsOverview) {
    this.profileForm.patchValue({
      fullName: model.profile.fullName,
      profileImageUrl: model.profile.profileImageUrl ?? '',
    });
    const hotelOptionIds = new Set(model.preferences.hotelOptions.map(hotel => hotel.hotelId));
    this.preferencesForm.patchValue({
      languageCode: model.preferences.languageCode,
      dateFormat: model.preferences.dateFormat,
      timeFormat: model.preferences.timeFormat,
      theme: model.preferences.theme,
      defaultLandingPage: model.preferences.defaultLandingPage ?? null,
      rowsPerPage: model.preferences.rowsPerPage,
      defaultHotelIds: this.canConfigureDefaultHotels(model)
        ? (model.preferences.defaultHotelIds ?? []).filter(hotelId => hotelOptionIds.has(hotelId))
        : [],
    });
  }

  private effectiveDefaultHotelIds(hotelOptions: readonly UserSettingsHotelOption[]) {
    const optionIds = this.hotelOptionIds(hotelOptions);
    const selectedIds = (this.preferencesForm.controls.defaultHotelIds.value ?? [])
      .filter(hotelId => optionIds.includes(hotelId));
    return selectedIds.length > 0 ? selectedIds : optionIds;
  }

  private hotelOptionIds(hotelOptions: readonly UserSettingsHotelOption[]) {
    return Array.from(new Set(hotelOptions.map(hotel => hotel.hotelId).filter(Boolean)));
  }

  private refreshSecurity() {
    this.service.getSecurity().subscribe({
      next: security => this.settings.update(current => current ? { ...current, security } : current),
      error: () => undefined,
    });
  }
}

function isStrongPassword(value: string) {
  return value.length >= 10 &&
    /[A-Z]/.test(value) &&
    /[a-z]/.test(value) &&
    /[0-9]/.test(value) &&
    /[^A-Za-z0-9]/.test(value);
}

function readError(error: unknown) {
  if (typeof error === 'object' && error !== null && 'error' in error) {
    const payload = (error as { error?: { error?: string; message?: string } | string }).error;
    if (typeof payload === 'string') return payload;
    return payload?.error ?? payload?.message ?? 'Request failed.';
  }

  return 'Request failed.';
}
