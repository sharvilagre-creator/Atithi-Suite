import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { RoomApiService } from '../../../core/services/room-api.service';
import { TranslationService } from '../../../core/services/translation.service';
import { RoomImportComponent } from './room-import.component';

describe('RoomImportComponent', () => {
  let fixture: ComponentFixture<RoomImportComponent>;
  let component: RoomImportComponent;
  let api: Record<string, SpyFn>;

  beforeEach(async () => {
    api = roomApi();
    await TestBed.configureTestingModule({
      imports: [RoomImportComponent],
      providers: [
        { provide: RoomApiService, useValue: api },
        { provide: TranslationService, useValue: translationService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(RoomImportComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads the import template into the CSV editor', () => {
    component.loadTemplate();

    expect(api['getRoomImportTemplate'].calls.length).toBe(1);
    expect(component.content).toContain('HotelCode,BuildingCode');
    expect(component.toast()?.message).toBe('Template loaded.');
  });

  it('validates CSV content and commits the returned batch', () => {
    component.content = 'HotelCode,BuildingCode\nHTL,MAIN';

    component.validateImport();
    component.commitImport();

    expect(api['validateRoomImport'].calls.length).toBe(1);
    expect(api['validateRoomImport'].calls[0][0]).toEqual({ fileName: 'rooms.csv', content: component.content });
    expect(component.validationResult()?.successCount).toBe(1);
    expect(api['commitRoomImport'].calls.length).toBe(1);
    expect(api['commitRoomImport'].calls[0][0]).toBe('batch-1');
    expect(component.commitResult()?.createdCount).toBe(1);
  });
});

const translationService = {
  translate: (key: string) => key,
  translateOrDefault: (_key: string, fallback: string, params?: Record<string, string | number>) =>
    interpolate(fallback, params),
};

function roomApi() {
  return {
    getRoomImportTemplate: spy(() => of('HotelCode,BuildingCode\nHTL,MAIN')),
    validateRoomImport: spy(() => of({
      batchId: 'batch-1',
      totalRows: 1,
      successCount: 1,
      failedCount: 0,
      rows: [{ rowNumber: 2, roomNumber: '201', status: 'Valid', message: 'Ready to import.' }],
    })),
    commitRoomImport: spy(() => of({
      batchId: 'batch-1',
      createdCount: 1,
      failedCount: 0,
      rows: [{ rowNumber: 2, roomNumber: '201', status: 'Created', message: 'Created', roomId: 'room-201' }],
    })),
  };
}

function interpolate(value: string, params?: Record<string, string | number>) {
  if (!params) return value;
  return Object.entries(params).reduce((message, [name, replacement]) => message.replaceAll(`{${name}}`, String(replacement)), value);
}

type SpyFn = ((...args: unknown[]) => unknown) & { calls: unknown[][] };

function spy(implementation: (...args: unknown[]) => unknown): SpyFn {
  const fn = ((...args: unknown[]) => {
    fn.calls.push(args);
    return implementation(...args);
  }) as SpyFn;
  fn.calls = [];
  return fn;
}
