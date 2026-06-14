import { CommonModule } from '@angular/common';
import { Component, ElementRef, ViewChild, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import {
  COMMON_CONTROLS,
  HELP_TOPICS,
  ROLE_QUICK_STARTS,
  STATUS_MEANINGS,
  TROUBLESHOOTING_CHECKS,
  WORKFLOWS,
  type HelpShell,
  type HelpTopic,
  type HelpTopicLink,
} from './help-center-content';

interface HelpGroup {
  readonly group: string;
  readonly topics: readonly HelpTopic[];
}

interface AvailableHelpLink {
  readonly label: string;
  readonly route: string;
}

@Component({
  selector: 'app-help-center-page',
  standalone: true,
  imports: [CommonModule, RouterLink],
  template: `
    <section class="mainTable-right help-center-surface">
      <section class="legacy-client-title-row help-title-row">
        <h3>Help Center</h3>
        <span>End user guide</span>
      </section>

      <section class="help-shell">
        <aside class="help-sidebar" aria-label="Help topics">
          <label class="help-search">
            <span>Search help</span>
            <span class="help-search-row">
              <input
                type="search"
                [value]="search()"
                aria-describedby="help-result-status"
                placeholder="Search topic, status, workflow, or module"
                (input)="updateSearch($any($event.target).value)"
              />
              @if (search()) {
                <button type="button" aria-label="Clear search" (click)="clearSearch()">Clear</button>
              }
            </span>
          </label>
          <p id="help-result-status" class="sr-only" aria-live="polite">{{ resultAnnouncement() }}</p>

          @for (group of groupedTopics(); track group.group) {
            <section class="help-nav-group">
              <strong>{{ group.group }}</strong>
              @for (topic of group.topics; track topic.id) {
                <button
                  type="button"
                  [class.active]="selectedTopicId() === topic.id"
                  [attr.aria-current]="selectedTopicId() === topic.id ? 'page' : null"
                  (click)="selectTopic(topic.id)"
                >
                  <span>{{ topic.title }}</span>
                  <small>{{ topic.summary }}</small>
                </button>
              }
            </section>
          } @empty {
            <section class="help-empty">
              <strong>No help topics found</strong>
              <button type="button" (click)="clearSearch()">Clear search</button>
            </section>
          }
        </aside>

        <main class="help-content">
          <section class="help-overview" aria-label="Application overview">
            <article>
              <span>Application</span>
              <strong>AtithiSuite PMS</strong>
              <small>Reservations, check-in, checkout, housekeeping, OTA, finance, reporting, and administration in one platform.</small>
            </article>
            <article>
              <span>Daily users</span>
              <strong>Hotel teams</strong>
              <small>Owner, front desk, reservations, accounts, housekeeping, maintenance, OTA, POS, admin, support, and guests.</small>
            </article>
            <article>
              <span>Best first step</span>
              <strong>Search or choose a topic</strong>
              <small>Use the topic list for module help, screen steps, status meanings, and troubleshooting.</small>
            </article>
          </section>

          @if (selectedTopic(); as topic) {
            <article class="help-topic">
              <header>
                <span>{{ topic.group }}</span>
                <h1 #topicTitle tabindex="-1">{{ topic.title }}</h1>
                <p>{{ topic.summary }}</p>
                @if (availableLinks().length) {
                  <nav class="help-topic-actions" aria-label="Related screens">
                    @for (link of availableLinks(); track link.route) {
                      <a [routerLink]="link.route">{{ link.label }}: {{ link.route }}</a>
                    }
                  </nav>
                }
              </header>

              <section class="help-block">
                <h2>Purpose</h2>
                <p>{{ topic.purpose }}</p>
              </section>

              <section class="help-info-grid">
                <section>
                  <h2>Who Uses This</h2>
                  <ul>
                    @for (user of topic.users; track user) {
                      <li>{{ user }}</li>
                    }
                  </ul>
                </section>

                @if (topic.screens?.length) {
                  <section>
                    <h2>Screen Areas</h2>
                    <ul>
                      @for (screen of topic.screens; track screen) {
                        <li>{{ screen }}</li>
                      }
                    </ul>
                  </section>
                }
              </section>

              @if (topic.whenToUse?.length) {
                <section class="help-block">
                  <h2>When To Use</h2>
                  <ul>
                    @for (item of topic.whenToUse; track item) {
                      <li>{{ item }}</li>
                    }
                  </ul>
                </section>
              }

              @if (topic.beforeStart?.length) {
                <section class="help-block help-before-start">
                  <h2>Before You Start</h2>
                  <ul>
                    @for (item of topic.beforeStart; track item) {
                      <li>{{ item }}</li>
                    }
                  </ul>
                </section>
              }

              @if (topic.fields?.length) {
                <section class="help-block">
                  <h2>Fields Explained</h2>
                  <ul class="help-chip-list">
                    @for (field of topic.fields; track field) {
                      <li>{{ field }}</li>
                    }
                  </ul>
                </section>
              }

              @if (topic.actions?.length) {
                <section class="help-block">
                  <h2>Common Actions</h2>
                  <ul class="help-chip-list">
                    @for (action of topic.actions; track action) {
                      <li>{{ action }}</li>
                    }
                  </ul>
                </section>
              }

              @if (topic.steps?.length) {
                <section class="help-block">
                  <h2>Step-by-step Process</h2>
                  <ol class="help-steps">
                    @for (step of topic.steps; track step) {
                      <li>{{ step }}</li>
                    }
                  </ol>
                </section>
              }

              @if (topic.rules?.length) {
                <section class="help-block help-rules">
                  <h2>Business Rules</h2>
                  <ul>
                    @for (rule of topic.rules; track rule) {
                      <li>{{ rule }}</li>
                    }
                  </ul>
                </section>
              }

              @if (topic.commonMistakes?.length) {
                <section class="help-block help-mistakes">
                  <h2>Common Mistakes</h2>
                  <ul>
                    @for (mistake of topic.commonMistakes; track mistake) {
                      <li>{{ mistake }}</li>
                    }
                  </ul>
                </section>
              }

              @if (topic.errors?.length) {
                <section class="help-block">
                  <h2>Common Errors</h2>
                  <ul class="help-chip-list warn">
                    @for (error of topic.errors; track error) {
                      <li>{{ error }}</li>
                    }
                  </ul>
                </section>
              }

              @if (topic.reports?.length) {
                <section class="help-block">
                  <h2>Related Reports</h2>
                  <ul class="help-chip-list reports">
                    @for (report of topic.reports; track report) {
                      <li>{{ report }}</li>
                    }
                  </ul>
                </section>
              }

              @if (topic.id === 'common-controls') {
                <section class="help-block help-table-block">
                  <h2>Common Buttons</h2>
                  <table>
                    <thead><tr><th>Button</th><th>Purpose</th></tr></thead>
                    <tbody>
                      @for (control of commonControls; track control[0]) {
                        <tr><td>{{ control[0] }}</td><td>{{ control[1] }}</td></tr>
                      }
                    </tbody>
                  </table>
                </section>

                <section class="help-block help-table-block">
                  <h2>Common Status Meanings</h2>
                  <table>
                    <thead><tr><th>Status</th><th>Meaning</th></tr></thead>
                    <tbody>
                      @for (status of statusMeanings; track status[0]) {
                        <tr><td>{{ status[0] }}</td><td>{{ status[1] }}</td></tr>
                      }
                    </tbody>
                  </table>
                </section>
              }

              @if (topic.id === 'role-quick-starts') {
                <section class="help-quick-start-grid">
                  @for (guide of roleQuickStarts; track guide.role) {
                    <article>
                      <h2>{{ guide.role }}</h2>
                      <ol>
                        @for (step of guide.steps; track step) {
                          <li>{{ step }}</li>
                        }
                      </ol>
                    </article>
                  }
                </section>
              }

              @if (topic.id === 'troubleshooting') {
                <section class="help-quick-start-grid">
                  @for (caseItem of troubleshootingChecks; track caseItem.title) {
                    <article>
                      <h2>{{ caseItem.title }}</h2>
                      <ul>
                        @for (check of caseItem.checks; track check) {
                          <li>{{ check }}</li>
                        }
                      </ul>
                    </article>
                  }
                </section>
              }
            </article>

            <section class="help-workflows" aria-label="End to end workflows">
              <header>
                <span>End-to-end Workflows</span>
                <strong>Common operating flows</strong>
              </header>
              @for (workflow of workflows; track workflow.name) {
                <article>
                  <h2>{{ workflow.name }}</h2>
                  <ol>
                    @for (step of workflow.steps; track step) {
                      <li>{{ step }}</li>
                    }
                  </ol>
                </article>
              }
            </section>
          } @else {
            <section class="help-no-results" aria-live="polite">
              <span>No matching help topic</span>
              <h1>Try another search</h1>
              <p>No help topics matched "{{ search() }}". Search by module name, screen name, status, role, workflow, or error message.</p>
              <ul>
                <li>Try "checkout", "room cleaning", "payment", "OTA", or "login".</li>
                <li>Use shorter words when you are not sure of the exact screen name.</li>
                <li>Clear search to browse all Help Center topics.</li>
              </ul>
              <button type="button" (click)="clearSearch()">Clear search</button>
            </section>
          }
        </main>
      </section>
    </section>
  `,
  styleUrl: './help-center-page.component.scss',
})
export class HelpCenterPageComponent {
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);

  @ViewChild('topicTitle') private topicTitle?: ElementRef<HTMLHeadingElement>;

  readonly commonControls = COMMON_CONTROLS;
  readonly statusMeanings = STATUS_MEANINGS;
  readonly roleQuickStarts = ROLE_QUICK_STARTS;
  readonly workflows = WORKFLOWS;
  readonly troubleshootingChecks = TROUBLESHOOTING_CHECKS;

  readonly search = signal('');
  readonly selectedTopicId = signal(HELP_TOPICS[0].id);
  readonly filteredTopics = computed(() => {
    const term = this.normalize(this.search());

    if (!term) {
      return HELP_TOPICS;
    }

    return HELP_TOPICS
      .map((topic, index) => ({ topic, index, rank: this.topicSearchRank(topic, term) }))
      .filter(match => Number.isFinite(match.rank))
      .sort((a, b) => a.rank - b.rank || a.index - b.index)
      .map(match => match.topic);
  });
  readonly groupedTopics = computed<readonly HelpGroup[]>(() => {
    const groups = new Map<string, HelpTopic[]>();

    for (const topic of this.filteredTopics()) {
      const topics = groups.get(topic.group) ?? [];
      topics.push(topic);
      groups.set(topic.group, topics);
    }

    return [...groups.entries()].map(([group, topics]) => ({ group, topics }));
  });
  readonly selectedTopic = computed<HelpTopic | null>(() => {
    const filteredTopics = this.filteredTopics();

    if (!filteredTopics.length) {
      return null;
    }

    return filteredTopics.find(topic => topic.id === this.selectedTopicId()) ?? filteredTopics[0];
  });
  readonly resultAnnouncement = computed(() => {
    const term = this.search().trim();
    const count = this.filteredTopics().length;

    if (!term) {
      return `${HELP_TOPICS.length} help topics available.`;
    }

    return count === 1
      ? `1 help topic found for ${term}.`
      : `${count} help topics found for ${term}.`;
  });
  readonly availableLinks = computed<readonly AvailableHelpLink[]>(() => {
    const topic = this.selectedTopic();
    const shell = this.currentShell();

    if (!topic?.links?.length) {
      return [];
    }

    return topic.links
      .filter(link => this.canUseLink(link))
      .map(link => ({ label: link.label, route: link.routeByShell[shell] }))
      .filter((link): link is AvailableHelpLink => Boolean(link.route));
  });

  updateSearch(value: string) {
    this.search.set(value);
    const firstTopic = this.filteredTopics()[0];

    if (firstTopic) {
      this.selectedTopicId.set(firstTopic.id);
    }
  }

  selectTopic(topicId: string) {
    this.selectedTopicId.set(topicId);
    this.focusSelectedHeading();
  }

  clearSearch() {
    this.search.set('');
    this.selectedTopicId.set(HELP_TOPICS[0].id);
    this.focusSelectedHeading();
  }

  private focusSelectedHeading() {
    setTimeout(() => this.topicTitle?.nativeElement.focus());
  }

  private currentShell(): HelpShell {
    return this.router.url.startsWith('/owner') ? 'owner' : 'admin';
  }

  private canUseLink(link: HelpTopicLink) {
    const permissions = link.permissions ?? [];

    if (!permissions.length) {
      return true;
    }

    return link.permissionMode === 'all'
      ? permissions.every(permission => this.auth.hasPermission(permission))
      : this.auth.hasAnyPermission(permissions);
  }

  private topicSearchRank(topic: HelpTopic, term: string) {
    const title = this.normalize(topic.title);
    const group = this.normalize(topic.group);
    const id = this.normalize(topic.id);

    if (title === term || id === term) {
      return 0;
    }

    const weightedText = [
      [topic.title, topic.group],
      [topic.summary, ...(topic.screens ?? []), ...(topic.fields ?? []), ...(topic.actions ?? [])],
      [
        topic.purpose,
        ...(topic.whenToUse ?? []),
        ...(topic.beforeStart ?? []),
        ...(topic.steps ?? []),
        ...(topic.rules ?? []),
        ...(topic.commonMistakes ?? []),
        ...(topic.errors ?? []),
        ...(topic.reports ?? []),
        ...(topic.links?.map(link => link.label) ?? []),
      ],
      [...topic.users],
    ];

    if (title.includes(term) || group.includes(term) || id.includes(term)) {
      return 1;
    }

    const matchedIndex = weightedText.findIndex(values => this.normalize(values.join(' ')).includes(term));

    return matchedIndex === -1 ? Number.POSITIVE_INFINITY : matchedIndex + 2;
  }

  private normalize(value: string) {
    return value
      .replace(/([a-z0-9])([A-Z])/g, '$1 $2')
      .replace(/[\\/_-]+/g, ' ')
      .trim()
      .toLowerCase()
      .replace(/\s+/g, ' ');
  }
}
