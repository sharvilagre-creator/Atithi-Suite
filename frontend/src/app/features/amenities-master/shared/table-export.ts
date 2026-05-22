export type AmenityExportFormat = 'Excel' | 'Pdf' | 'Csv';
export type AmenityExportCell = string | number | boolean | null | undefined;

export interface AmenityExportPayload {
  title: string;
  fileBaseName: string;
  headers: string[];
  rows: AmenityExportCell[][];
}

export function exportAmenityTable(payload: AmenityExportPayload, format: AmenityExportFormat) {
  if (format === 'Csv') {
    exportCsv(payload);
    return;
  }

  if (format === 'Excel') {
    exportExcel(payload);
    return;
  }

  exportPdf(payload);
}

export function exportDomTable(table: HTMLTableElement, format: AmenityExportFormat, title: string, fileBaseName: string) {
  const payload = payloadFromDomTable(table, title, fileBaseName);
  if (!payload.rows.length) return false;
  exportAmenityTable(payload, format);
  return true;
}

function payloadFromDomTable(table: HTMLTableElement, title: string, fileBaseName: string): AmenityExportPayload {
  const headerCells = Array.from(table.tHead?.rows[0]?.cells ?? []);
  const skippedIndexes = new Set<number>();
  const headers = headerCells
    .map((cell, index) => {
      const text = normalizeCellText(cell.textContent);
      if (isActionHeader(text)) {
        skippedIndexes.add(index);
        return '';
      }
      return text;
    })
    .filter(Boolean);

  const rows = Array.from(table.tBodies[0]?.rows ?? [])
    .filter(row => !isHidden(row))
    .map(row =>
      Array.from(row.cells)
        .filter((_, index) => !skippedIndexes.has(index))
        .map(cell => normalizeCellText(cell.textContent))
    )
    .filter(row => row.some(value => value !== ''));

  return {
    title,
    fileBaseName,
    headers,
    rows,
  };
}

function exportCsv(payload: AmenityExportPayload) {
  const csv = [payload.headers, ...payload.rows]
    .map(row => row.map(value => csvEscape(value)).join(','))
    .join('\r\n');
  downloadBlob(new Blob([csv], { type: 'text/csv;charset=utf-8;' }), `${safeFileName(payload.fileBaseName)}.csv`);
}

function exportExcel(payload: AmenityExportPayload) {
  const html = `<!doctype html><html><head><meta charset="utf-8"></head><body>${tableHtml(payload)}</body></html>`;
  downloadBlob(new Blob([html], { type: 'application/vnd.ms-excel;charset=utf-8;' }), `${safeFileName(payload.fileBaseName)}.xls`);
}

function exportPdf(payload: AmenityExportPayload) {
  const popup = window.open('', '_blank', 'width=1000,height=720');
  if (!popup) return;

  popup.document.write(`<!doctype html>
    <html>
      <head>
        <meta charset="utf-8">
        <title>${escapeHtml(payload.title)}</title>
        <style>
          body { color: #10263d; font-family: Arial, sans-serif; margin: 24px; }
          h1 { font-size: 18px; margin: 0 0 16px; }
          table { border-collapse: collapse; width: 100%; font-size: 11px; }
          th { background: #173f63; color: #fff; }
          th, td { border: 1px solid #c8d6e3; padding: 7px 8px; text-align: left; vertical-align: top; }
          tr:nth-child(even) td { background: #f6f9fc; }
        </style>
      </head>
      <body>
        <h1>${escapeHtml(payload.title)}</h1>
        ${tableHtml(payload)}
      </body>
    </html>`);
  popup.document.close();
  popup.focus();
  popup.print();
}

function tableHtml(payload: AmenityExportPayload) {
  return `<table><thead><tr>${payload.headers.map(header => `<th>${escapeHtml(header)}</th>`).join('')}</tr></thead><tbody>${payload.rows
    .map(row => `<tr>${row.map(cell => `<td>${escapeHtml(formatCell(cell))}</td>`).join('')}</tr>`)
    .join('')}</tbody></table>`;
}

function csvEscape(value: AmenityExportCell) {
  const text = formatCell(value);
  return /[",\r\n]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text;
}

function formatCell(value: AmenityExportCell) {
  if (value === null || value === undefined) return '';
  return String(value);
}

function downloadBlob(blob: Blob, fileName: string) {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = fileName;
  document.body.appendChild(link);
  link.click();
  link.remove();
  URL.revokeObjectURL(url);
}

function escapeHtml(value: string) {
  return value
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

function safeFileName(value: string) {
  return value.trim().replace(/[^a-z0-9-_]+/gi, '-').replace(/^-+|-+$/g, '') || 'export';
}

function normalizeCellText(value: string | null) {
  return (value ?? '').replace(/\s+/g, ' ').trim();
}

function isActionHeader(value: string) {
  return ['action', 'actions', 'manage'].includes(value.trim().toLowerCase());
}

function isHidden(element: HTMLElement) {
  const style = window.getComputedStyle(element);
  return style.display === 'none' || style.visibility === 'hidden';
}
