import html2canvas from "html2canvas";

export async function exportElementToPng(elementId:string, filename = 'analitycs.png') {
    const element = document.getElementById(elementId);
    if (!element) return;

    const canvas = await html2canvas(element, { backgroundColor: '#ffffff', scale: 2 });
    const link = document.createElement('a');
    link.download = filename;
    link.href = canvas.toDataURL('image/png');
    link.click();
}

export function exportRowsToCsv(rows:Record<string, unknown>[], filename = 'report.csv') {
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