import html2canvas from "html2canvas";

/**
 * Снимает скриншот указанного DOM-элемента (например, блока с графиками) и скачивает его в формате PNG.
 * @param elementId ID HTML-элемента на странице
 * @param filename Имя сохраняемого файла
 */
export async function exportElementToPng(elementId: string, filename = 'analitycs.png') {
    const element = document.getElementById(elementId);
    if (!element) return;

    // Рендеринг элемента на canvas с двойным масштабом (scale: 2) для четкости изображения
    const canvas = await html2canvas(element, { backgroundColor: '#ffffff', scale: 2 });
    const link = document.createElement('a');
    link.download = filename;
    link.href = canvas.toDataURL('image/png');
    link.click();
}

/**
 * Преобразует массив объектов в CSV-файл (с разделителем «;» и BOM для корректного открытия в Excel) и запускает скачивание.
 * @param rows Массив записей для экспорта
 * @param filename Имя сохраняемого CSV-файла
 */
export function exportRowsToCsv(rows: Record<string, unknown>[], filename = 'report.csv') {
    if (!rows || !rows.length) return;

    // Формирование заголовков и строк таблицы с экранированием двойных кавычек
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

    // Добавление UTF-8 BOM (\uFEFF), чтобы кириллица корректно отображалась в Microsoft Excel
    const blob = new Blob(['\uFEFF' + csvContent], { type: 'text/csv;charset=utf-8;' });
    const link = document.createElement('a');
    link.href = URL.createObjectURL(blob);
    link.download = filename;
    link.click();
}
