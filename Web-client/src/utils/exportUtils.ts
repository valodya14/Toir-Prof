import html2canvas from "html2canvas";

/**
 * Экспортирует DOM-элемент в изображение PNG.
 */
export async function exportElementToPng(elementId: string, filename = 'analytics.png') {
    const element = document.getElementById(elementId);
    if (!element) return;

    const canvas = await html2canvas(element, { backgroundColor: '#ffffff', scale: 2 });
    const link = document.createElement('a');
    link.download = filename;
    link.href = canvas.toDataURL('image/png');
    link.click();
}

/**
 * Экспортирует выбранный блок или всю страницу целиком в PDF через рендеринг высокого разрешения и окно сохранения PDF.
 */
export async function exportElementToPdf(elementId: string, title = 'Отчёт ИС ТОиР-Проф') {
    const element = document.getElementById(elementId);
    if (!element) return;

    const canvas = await html2canvas(element, { backgroundColor: '#ffffff', scale: 1.5 });
    const imgData = canvas.toDataURL('image/png');

    const printWin = window.open('', '_blank', 'width=1100,height=800');
    if (!printWin) return;

    printWin.document.write(`
      <html>
        <head><title>${title}</title></head>
        <body style="margin:0; padding:16px; text-align:center;">
          <img src="${imgData}" style="max-width:100%; height:auto;" onload="window.print(); window.close();" />
        </body>
      </html>
    `);
    printWin.document.close();
}

/**
 * Экспортирует массив объектов в CSV (разделитель ';', кодировка UTF-8 с BOM для Excel).
 */
export function exportRowsToCsv(rows: Record<string, unknown>[], filename = 'report.csv') {
    if (!rows || !rows.length) return;

    const headers = Object.keys(rows[0]);
    const csvContent = [
        headers.join(';'),
        ...rows.map((row) =>
            headers
                .map((field) => {
                    const val = row[field] ?? '';
                    return `"${String(val).replace(/"/g, '""')}"`;
                })
                .join(';')
        ),
    ].join('\n');

    const blob = new Blob(['\uFEFF' + csvContent], { type: 'text/csv;charset=utf-8;' });
    const link = document.createElement('a');
    link.href = URL.createObjectURL(blob);
    link.download = filename;
    link.click();
}
