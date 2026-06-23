import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ListPreferencesService } from '../../../core/services/list-preferences.service';
import { TranslationService } from '../../../core/services/translation.service';
import { AmenityPagerComponent } from './amenity-pager.component';

class FakeTranslationService {
  translate(key: string) {
    return ({
      'common.tablePagination': 'Table pagination',
      'common.of': 'of',
      'common.page': 'Page',
      'common.rows': 'Rows',
      'common.previous': 'Previous',
      'common.next': 'Next',
      'common.pageNavigation': 'Page navigation',
      'common.srNo': 'Sr.No',
      'common.serialNumber': 'Serial number',
    } as Record<string, string>)[key] ?? key;
  }

  translateOrDefault(key: string | undefined, fallback: string) {
    if (!key) return fallback;
    const translated = this.translate(key);
    return translated === key ? fallback : translated;
  }
}

@Component({
  standalone: true,
  imports: [AmenityPagerComponent],
  template: `
    <section class="amenity-table-wrap">
      <section class="amenity-table-scroll">
        <table class="amenity-grid">
          <thead>
            <tr>
              <th>Name</th>
              <th>Status</th>
            </tr>
          </thead>
          <tbody>
            @for (row of rows; track row.name) {
              <tr>
                <td>{{ row.name }}</td>
                <td>{{ row.status }}</td>
              </tr>
            }
          </tbody>
        </table>
      </section>
      <app-amenity-pager
        [length]="length"
        [pageIndex]="pageIndex"
        [pageSize]="pageSize"
        [pageSizeOptions]="[2, 5]"
        [enableExport]="false"
        [enableDomSorting]="false"
        (page)="pageIndex = $event.pageIndex; pageSize = $event.pageSize"
      />
    </section>
  `,
})
class PagerHostComponent {
  length = 5;
  pageIndex = 1;
  pageSize = 2;
  rows = [
    { name: 'Room 103', status: 'Active' },
    { name: 'Room 104', status: 'Active' },
  ];
}

describe('AmenityPagerComponent', () => {
  let fixture: ComponentFixture<PagerHostComponent>;

  beforeEach(async () => {
    localStorage.clear();
    await TestBed.configureTestingModule({
      imports: [PagerHostComponent],
      providers: [{ provide: TranslationService, useClass: FakeTranslationService }],
    }).compileComponents();

    fixture = TestBed.createComponent(PagerHostComponent);
  });

  afterEach(() => {
    localStorage.clear();
  });

  it('adds a Sr.No column with page-aware row numbers', async () => {
    fixture.detectChanges();
    await settlePager();
    fixture.detectChanges();

    const headerCells = cellText('thead th');
    const serialCells = cellText('tbody td.amenity-sr-no-cell');

    expect(headerCells[0]).toBe('Sr.No');
    expect(serialCells).toEqual(['3', '4']);
  });

  it('reapplies serial cells after list rows rerender', async () => {
    fixture.detectChanges();
    await settlePager();

    fixture.componentInstance.rows = [
      { name: 'Room 105', status: 'Inactive' },
      { name: 'Room 106', status: 'Active' },
    ];
    fixture.detectChanges();
    await settlePager();
    fixture.detectChanges();

    const serialCells = cellText('tbody td.amenity-sr-no-cell');
    const text = fixture.nativeElement.textContent as string;

    expect(serialCells).toEqual(['3', '4']);
    expect(text).toContain('Room 105');
    expect(text).not.toContain('Room 103');
  });

  it('moves the Sr.No header and cells back to the first column after table refreshes', async () => {
    fixture.detectChanges();
    await settlePager();
    fixture.detectChanges();

    const headerRow = fixture.nativeElement.querySelector('thead tr') as HTMLTableRowElement;
    const serialHeader = fixture.nativeElement.querySelector('thead th.amenity-sr-no-cell') as HTMLTableCellElement;
    headerRow.appendChild(serialHeader);
    fixture.nativeElement.querySelectorAll('tbody tr').forEach((row: HTMLTableRowElement) => {
      const serialCell = row.querySelector('td.amenity-sr-no-cell');
      if (serialCell) row.appendChild(serialCell);
    });

    fixture.detectChanges();
    await settlePager();
    fixture.detectChanges();

    const firstHeader = fixture.nativeElement.querySelector('thead th:first-child') as HTMLTableCellElement;
    const firstBodyCells = cellText('tbody tr td:first-child');

    expect(firstHeader.textContent?.trim()).toBe('Sr.No');
    expect(firstBodyCells).toEqual(['3', '4']);
  });

  it('applies the saved rows-per-page preference to the host pager', async () => {
    TestBed.inject(ListPreferencesService).setRowsPerPage(5);

    fixture.detectChanges();
    await settlePager();
    fixture.detectChanges();

    const options = cellText('option');

    expect(fixture.componentInstance.pageSize).toBe(5);
    expect(options).toContain('5');
  });

  function cellText(selector: string) {
    const cells = fixture.nativeElement.querySelectorAll(selector) as NodeListOf<Element>;
    return Array.from(cells, cell => cell.textContent?.trim() ?? '');
  }

  function settlePager() {
    return new Promise(resolve => setTimeout(resolve, 0));
  }
});
