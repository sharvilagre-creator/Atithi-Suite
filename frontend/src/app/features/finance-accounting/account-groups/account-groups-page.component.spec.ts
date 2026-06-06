import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import type { AccountGroup } from '../../../core/models/finance.model';
import { FinanceSetupService } from '../../../core/services/finance-setup.service';
import { AccountGroupsPageComponent } from './account-groups-page.component';

describe('AccountGroupsPageComponent', () => {
  let fixture: ComponentFixture<AccountGroupsPageComponent>;
  let component: AccountGroupsPageComponent;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AccountGroupsPageComponent],
      providers: [
        {
          provide: FinanceSetupService,
          useValue: {
            accountGroups: vi.fn(() => of([accountGroup()])),
            saveAccountGroup: vi.fn(() => of(accountGroup())),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AccountGroupsPageComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads groups and keeps the form collapsed by default', () => {
    expect(component.groups.length).toBe(1);
    expect(component.showForm).toBe(false);
    expect(fixture.nativeElement.querySelector('form.finance-form')).toBeNull();
  });

  it('opens edit mode for a selected group', () => {
    component.edit(accountGroup({ groupCode: 'REV', groupName: 'Revenue', accountClass: 'Income' }));
    fixture.detectChanges();

    expect(component.showForm).toBe(true);
    expect(component.form.groupCode).toBe('REV');
    expect(component.form.accountClass).toBe('Income');
  });
});

function accountGroup(overrides: Partial<AccountGroup> = {}): AccountGroup {
  return {
    accountGroupId: 'group-1',
    groupCode: 'AST',
    groupName: 'Assets',
    parentGroupId: null,
    accountClass: 'Asset',
    displayOrder: 1,
    status: 'Active',
    ...overrides,
  };
}
