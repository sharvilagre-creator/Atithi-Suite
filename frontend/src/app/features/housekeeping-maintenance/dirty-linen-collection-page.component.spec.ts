import { TestBed } from '@angular/core/testing';
import { throwError } from 'rxjs';

import { LinenLaundryService } from '../../core/services/linen-laundry.service';
import { DirtyLinenCollectionPageComponent } from './dirty-linen-collection-page.component';
import { linenPageProviders, sampleDocument } from './linen-component-test-support.test-support';

type ServiceSpy = Record<string, ReturnType<typeof vi.fn>>;

describe('DirtyLinenCollectionPageComponent', () => {
  it('loads dirty collection drafts with room, source, destination, and task fields', async () => {
    const { fixture, component, service } = await createComponent();

    expect(component.config.documentType).toBe('dirty-collections');
    expect(component.config.lineMode).toBe('quantity');
    expect(service['documents']).toHaveBeenCalledWith('hotel-1', 'dirty-collections', component.query);
    expect(text(fixture)).toContain('Dirty Linen Collections');
    expect(text(fixture)).toContain('Room ID');
    expect(text(fixture)).toContain('Task ID');
    expect(text(fixture)).toContain('Dirty Destination');
  });

  it('supports line editing, save draft, post, and cancel actions', async () => {
    const { component, service } = await createComponent();

    component.addLine();
    component.removeLine(0);
    component.form.housekeepingTaskId = 'task-1';
    component.submit();
    component.post(sampleDocument);
    component.cancel(sampleDocument);

    expect(component.form.lines).toHaveLength(1);
    expect(service['saveDocument']).toHaveBeenCalledWith('hotel-1', 'dirty-collections', expect.objectContaining({
      housekeepingTaskId: 'task-1',
    }));
    expect(service['postDocument']).toHaveBeenCalledWith('hotel-1', 'dirty-collections', 'doc-1', expect.any(Object));
    expect(service['cancelDocument']).toHaveBeenCalledWith('hotel-1', 'dirty-collections', 'doc-1', expect.any(Object));
  });

  it('shows post errors without clearing the draft', async () => {
    const { fixture, component } = await createComponent({
      postDocument: vi.fn(() => throwError(() => ({ error: { message: 'Dirty destination is required.' } }))),
    });

    component.post(sampleDocument);
    fixture.detectChanges();

    expect(component.errorMessage).toBe('Dirty destination is required.');
    expect(component.form.lines).toHaveLength(1);
  });
});

async function createComponent(overrides = {}) {
  await TestBed.configureTestingModule({
    imports: [DirtyLinenCollectionPageComponent],
    providers: linenPageProviders(overrides),
  }).compileComponents();

  const fixture = TestBed.createComponent(DirtyLinenCollectionPageComponent);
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
