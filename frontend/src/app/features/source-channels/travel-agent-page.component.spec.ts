import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { of } from 'rxjs';
import { SourceChannelService } from '../../core/services/source-channel.service';
import { ShellTopFilterDrawerService } from '../../shared/components/shell-top-filter-drawer/shell-top-filter-drawer.service';
import { SourceChannelUnsavedChangesService } from './source-channel-unsaved-changes.service';
import { TravelAgentPageComponent } from './travel-agent-page.component';

describe('TravelAgentPageComponent', () => {
  let fixture: ComponentFixture<TravelAgentPageComponent>;
  let service: Record<string, ReturnType<typeof vi.fn>>;

  beforeEach(async () => {
    service = sourceChannelService();
    await TestBed.configureTestingModule({
      imports: [TravelAgentPageComponent],
      providers: [
        { provide: SourceChannelService, useValue: service },
        ShellTopFilterDrawerService,
        { provide: ActivatedRoute, useValue: routeStub() },
        { provide: Router, useValue: { navigate: vi.fn() } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(TravelAgentPageComponent);
    fixture.detectChanges();
  });

  it('moves travel agent filters except search into the top drawer', () => {
    const shellFilters = TestBed.inject(ShellTopFilterDrawerService);

    expect(fixture.nativeElement.querySelector('input[type="search"]')).not.toBeNull();
    expect(fixture.nativeElement.querySelectorAll('header.source-channel-toolbar select').length).toBe(0);
    expect(shellFilters.fields().map(field => field.id)).toEqual(['hotelId', 'agentType', 'status']);

    shellFilters.setFilter('hotelId', 'hotel-1');
    shellFilters.setFilter('agentType', 'OTA');
    shellFilters.setFilter('status', 'Blocked');
    shellFilters.applyFilters();

    expect(service['listTravelAgents']).toHaveBeenLastCalledWith('hotel-1', expect.objectContaining({
      page: 1,
      agentType: 'OTA',
      status: 'Blocked',
    }));
  });

  it('renders requested grid columns', () => {
    const headers = Array.from(fixture.nativeElement.querySelectorAll('th') as NodeListOf<HTMLElement>).map(item => item.textContent.trim());

    expect(headers).toEqual([
      'Agent Code',
      'Agent Name',
      'Agent Type',
      'Contact Person',
      'Contact Phone',
      'Commission Type',
      'Commission Value',
      'Payment Terms',
      'Status',
      'Actions',
    ]);
  });

  it('renders form fields, required indicators, and requested values', () => {
    fixture.componentInstance.openDialog();
    fixture.detectChanges();
    const text = fixture.nativeElement.textContent as string;
    const options = Array.from(fixture.nativeElement.querySelectorAll('option') as NodeListOf<HTMLElement>).map(item => item.textContent.trim());

    expect(text).toContain('Agent Code *');
    expect(text).toContain('Agent Name *');
    expect(text).toContain('Agent Type *');
    expect(text).toContain('Contact Person Name');
    expect(text).toContain('Contact Email');
    expect(text).toContain('Payment Terms Days');
    expect(text).toContain('External Agent Code');
    expect(text).toContain('Remarks');
    expect(options).toEqual(expect.arrayContaining(['TravelAgent', 'OTA', 'CorporateAgent', 'LocalAgent', 'ChannelManager']));
    expect(options).toEqual(expect.arrayContaining(['None', 'Percentage', 'FixedAmount', 'PerBooking', 'PerNight']));
  });

  it('shows field-level validation messages without clearing the draft', () => {
    const component = fixture.componentInstance;
    component.openDialog();
    component.draft.agentCode = 'OTA-BOOKING';
    component.fieldErrors = { contactEmail: ['Contact email must be a valid email address.'] };
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Contact email must be a valid email address.');
    expect(component.draft.agentCode).toBe('OTA-BOOKING');
  });

  it('confirms before deleting a travel agent', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);

    fixture.componentInstance.remove(fixture.componentInstance.rows[0]);

    expect(window.confirm).toHaveBeenCalledWith('Delete agent OTA-BOOKING?');
    expect(service['deleteTravelAgent']).toHaveBeenCalledWith('hotel-1', 'agent-1');
  });

  it('publishes dirty state for tab navigation warnings', () => {
    const unsaved = TestBed.inject(SourceChannelUnsavedChangesService);

    fixture.componentInstance.openDialog();
    fixture.componentInstance.markDialogDirty();

    expect(unsaved.hasUnsavedChanges()).toBe(true);
  });
});

function routeStub(params: Record<string, string> = {}) {
  return { snapshot: { queryParamMap: convertToParamMap(params) } };
}

function sourceChannelService() {
  return {
    getLookups: vi.fn(() => of({
      sourceTypes: ['Direct'],
      agentTypes: ['TravelAgent', 'OTA', 'CorporateAgent', 'LocalAgent', 'ChannelManager'],
      commissionTypes: ['None', 'Percentage', 'FixedAmount', 'PerBooking', 'PerNight'],
      statuses: ['Active', 'Inactive'],
      hotels: [{ id: 'hotel-1', code: 'HTL', name: 'Atithi Test Hotel', status: 'Active' }],
    })),
    listTravelAgents: vi.fn(() => of({
      items: [{
        id: 'agent-1',
        hotelId: 'hotel-1',
        hotelName: 'Atithi Test Hotel',
        agentCode: 'OTA-BOOKING',
        agentName: 'Booking.com',
        agentType: 'OTA',
        contactPersonName: 'Connectivity Desk',
        contactEmail: 'desk@example.com',
        contactPhone: '+91-80000-20000',
        commissionType: 'Percentage',
        commissionValue: 15,
        paymentTermsDays: 15,
        externalAgentCode: 'BOOKING',
        status: 'Active',
        remarks: 'Preferred OTA',
      }],
      totalCount: 1,
      page: 1,
      size: 20,
      pageSize: 20,
    })),
    createTravelAgent: vi.fn(() => of({})),
    updateTravelAgent: vi.fn(() => of(null)),
    deleteTravelAgent: vi.fn(() => of(null)),
  };
}
