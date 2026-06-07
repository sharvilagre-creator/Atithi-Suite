import { TestBed } from '@angular/core/testing';
import { throwError } from 'rxjs';

import { LinenLaundryService } from '../../core/services/linen-laundry.service';
import { linenPageProviders, sampleDocument } from './linen-component-test-support.test-support';
import { LinenIssuePageComponent } from './linen-issue-page.component';

type ServiceSpy = Record<string, ReturnType<typeof vi.fn>>;

describe('LinenIssuePageComponent', () => {
  it('loads linen issues with room, floor, issue target, and task linkage fields', async () => {
    const { fixture, component, service } = await createComponent();

    expect(component.config.documentType).toBe('issues');
    expect(component.config.lineMode).toBe('issue');
    expect(service['documents']).toHaveBeenCalledWith('hotel-1', 'issues', component.query);
    expect(text(fixture)).toContain('Linen Issues');
    expect(text(fixture)).toContain('Floor ID');
    expect(text(fixture)).toContain('Issue To');
    expect(text(fixture)).toContain('Task ID');
  });

  it('saves clean issue drafts and supports post and cancel', async () => {
    const { component, service } = await createComponent();

    component.form.fromLocationId = 'main-store';
    component.form.toLocationId = 'floor-pantry';
    component.form.floorId = 2;
    component.form.issueToType = 'FloorPantry';
    component.form.housekeepingTaskId = 'task-1';
    component.submit();
    component.post(sampleDocument);
    component.cancel(sampleDocument);

    expect(service['saveDocument']).toHaveBeenCalledWith('hotel-1', 'issues', expect.objectContaining({
      floorId: 2,
      issueToType: 'FloorPantry',
      housekeepingTaskId: 'task-1',
    }));
    expect(service['postDocument']).toHaveBeenCalledWith('hotel-1', 'issues', 'doc-1', expect.any(Object));
    expect(service['cancelDocument']).toHaveBeenCalledWith('hotel-1', 'issues', 'doc-1', expect.any(Object));
  });

  it('shows clean-stock validation failures', async () => {
    const { fixture, component } = await createComponent({
      postDocument: vi.fn(() => throwError(() => ({ error: { message: 'Only clean stock can be issued.' } }))),
    });

    component.post(sampleDocument);
    fixture.detectChanges();

    expect(component.errorMessage).toBe('Only clean stock can be issued.');
    expect(text(fixture)).toContain('Only clean stock can be issued.');
  });
});

async function createComponent(overrides = {}) {
  await TestBed.configureTestingModule({
    imports: [LinenIssuePageComponent],
    providers: linenPageProviders(overrides),
  }).compileComponents();

  const fixture = TestBed.createComponent(LinenIssuePageComponent);
  fixture.detectChanges();

  return {
    fixture,
    component: fixture.componentInstance,
    service: TestBed.inject(LinenLaundryService) as unknown as ServiceSpy,
  };
}

function text(fixture: { nativeElement: HTMLElement }) {
  return fixture.nativeElement.textContent ?? '';
}
