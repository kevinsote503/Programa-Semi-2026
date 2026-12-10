/**
 * @file reportes.js
 * @description Centro de 10 Reportes (5 Básicos + 5 Avanzados) alimentado por C# ASP.NET Core + SQL Server 3FN,
 *              con gráficas dinámicas interactivas (Chart.js), exportación CSV, descarga PNG e impresión/PDF con gráfica.
 */

(function () {
  'use strict';

  let catalogo = [];
  let reporteActual = 1;
  let datosActuales = null;
  let textoFiltro = '';
  let timer = null;
  let chartInstance = null;
  let tipoGraficaOverride = 'auto'; // 'auto' | 'bar' | 'doughnut' | 'line'

  const PALETA = [
    '#2563eb', // blue-600
    '#7c3aed', // violet-600
    '#059669', // emerald-600
    '#d97706', // amber-600
    '#e11d48', // rose-600
    '#0891b2', // cyan-600
    '#4f46e5', // indigo-600
    '#ea580c', // orange-600
    '#65a30d', // lime-600
    '#db2777', // pink-600
  ];

  function esc(val) {
    return window.CampusFindLayout.escapeHtml(val);
  }

  function agruparConteo(filas, key) {
    const map = new Map();
    for (const f of filas) {
      const k = String(f[key] ?? 'Sin dato');
      map.set(k, (map.get(k) || 0) + 1);
    }
    return {
      labels: Array.from(map.keys()),
      values: Array.from(map.values()),
    };
  }

  function construirConfigGrafica(numero, filas) {
    if (!Array.isArray(filas) || filas.length === 0) return null;

    let defaultType = 'bar';
    let labels = [];
    let datasets = [];
    let chartSubtitle = '';
    let horizontal = false;

    switch (numero) {
      case 1: {
        defaultType = 'bar';
        labels = filas.map((f) => f.categoria);
        datasets = [
          { label: 'Perdidos', data: filas.map((f) => Number(f.perdidos) || 0), backgroundColor: '#e11d48', borderRadius: 6 },
          { label: 'Encontrados', data: filas.map((f) => Number(f.encontrados) || 0), backgroundColor: '#2563eb', borderRadius: 6 },
          { label: 'Recuperados', data: filas.map((f) => Number(f.recuperados) || 0), backgroundColor: '#059669', borderRadius: 6 },
        ];
        chartSubtitle = 'Comparativa por categoría y estado';
        break;
      }
      case 2: {
        defaultType = 'bar';
        horizontal = true;
        labels = filas.map((f) => f.ubicacion);
        datasets = [
          { label: 'Total Objetos', data: filas.map((f) => Number(f.total_objetos) || 0), backgroundColor: PALETA, borderRadius: 6 },
        ];
        chartSubtitle = 'Concentración de reportes por área del campus';
        break;
      }
      case 3: {
        defaultType = 'doughnut';
        labels = filas.map((f) => String(f.estado).toUpperCase());
        datasets = [
          { label: 'Objetos', data: filas.map((f) => Number(f.total_objetos) || 0), backgroundColor: ['#e11d48', '#2563eb', '#059669'] },
        ];
        chartSubtitle = 'Distribución porcentual por estado del objeto';
        break;
      }
      case 4: {
        defaultType = 'doughnut';
        labels = filas.map((f) => String(f.rol).toUpperCase());
        datasets = [
          { label: 'Usuarios', data: filas.map((f) => Number(f.total_usuarios) || 0), backgroundColor: ['#2563eb', '#d97706', '#059669', '#7c3aed'] },
        ];
        chartSubtitle = 'Distribución de cuentas registradas por rol';
        break;
      }
      case 5: {
        defaultType = 'doughnut';
        labels = filas.map((f) => String(f.estado_reclamacion).toUpperCase());
        datasets = [
          { label: 'Reclamaciones', data: filas.map((f) => Number(f.total_reclamaciones) || 0), backgroundColor: ['#d97706', '#059669', '#e11d48'] },
        ];
        chartSubtitle = 'Estado de dictámenes de reclamación';
        break;
      }
      case 6: {
        defaultType = 'bar';
        const grp = agruparConteo(filas, 'categoria');
        labels = grp.labels;
        datasets = [
          { label: 'Objetos en Inventario', data: grp.values, backgroundColor: PALETA, borderRadius: 6 },
        ];
        chartSubtitle = 'Resumen visual del inventario filtrado por categoría';
        break;
      }
      case 7: {
        defaultType = 'doughnut';
        const grp = agruparConteo(filas, 'dictamen');
        labels = grp.labels.map((l) => l.toUpperCase());
        datasets = [
          { label: 'Reclamaciones', data: grp.values, backgroundColor: ['#d97706', '#059669', '#e11d48', '#2563eb'] },
        ];
        chartSubtitle = 'Distribución por dictamen en trazabilidad';
        break;
      }
      case 8: {
        defaultType = 'bar';
        labels = filas.map((f) => `Acta #${f.acta_id} (${String(f.objeto).slice(0, 22)})`);
        datasets = [
          {
            label: 'Horas hasta recuperación',
            data: filas.map((f) => parseInt(String(f.horas_recuperacion || '0'), 10) || 0),
            backgroundColor: '#059669',
            borderRadius: 6,
          },
        ];
        chartSubtitle = 'Tiempo de recuperación en horas por acta oficial';
        break;
      }
      case 9: {
        defaultType = 'bar';
        labels = filas.map((f) => f.nombre);
        datasets = [
          { label: 'Objetos Reportados', data: filas.map((f) => Number(f.objetos_reportados) || 0), backgroundColor: '#2563eb', borderRadius: 6 },
          { label: 'Reclamaciones Enviadas', data: filas.map((f) => Number(f.reclamaciones_enviadas) || 0), backgroundColor: '#7c3aed', borderRadius: 6 },
        ];
        chartSubtitle = 'Ranking comparativo de participación universitaria';
        break;
      }
      case 10: {
        defaultType = 'bar';
        horizontal = true;
        labels = filas.map((f) => String(f.objeto).slice(0, 32));
        datasets = [
          { label: 'Días sin reclamar', data: filas.map((f) => Number(f.dias_sin_reclamar) || 0), backgroundColor: '#d97706', borderRadius: 6 },
        ];
        chartSubtitle = 'Antigüedad en días de objetos pendientes sin reclamación';
        break;
      }
      default:
        return null;
    }

    const tipoFinal = tipoGraficaOverride === 'auto' ? defaultType : tipoGraficaOverride;

    // Si el usuario elige 'doughnut' en un reporte multi-dataset, resumir el primer dataset o suma total
    let datasetsFinales = datasets;
    if (tipoFinal === 'doughnut' && datasets.length > 1) {
      const sumas = labels.map((_, idx) => datasets.reduce((acc, ds) => acc + (Number(ds.data[idx]) || 0), 0));
      datasetsFinales = [{ label: 'Total', data: sumas, backgroundColor: PALETA }];
    } else if (tipoFinal === 'line') {
      datasetsFinales = datasets.map((ds, i) => ({
        ...ds,
        borderColor: typeof ds.backgroundColor === 'string' ? ds.backgroundColor : PALETA[i % PALETA.length],
        backgroundColor: 'rgba(37, 99, 235, 0.12)',
        fill: true,
        tension: 0.32,
        pointRadius: 4,
      }));
    }

    const esCircular = tipoFinal === 'doughnut';
    return {
      subtitle: chartSubtitle,
      config: {
        type: tipoFinal,
        data: { labels, datasets: datasetsFinales },
        options: {
          responsive: true,
          maintainAspectRatio: false,
          indexAxis: !esCircular && horizontal && tipoFinal === 'bar' ? 'y' : 'x',
          plugins: {
            legend: {
              position: esCircular ? 'right' : 'top',
              labels: { font: { family: "'Plus Jakarta Sans', sans-serif", size: 11, weight: '600' }, color: '#334155' },
            },
            tooltip: {
              backgroundColor: '#0f172a',
              padding: 10,
              cornerRadius: 8,
            },
          },
          scales: esCircular
            ? {}
            : {
                x: { grid: { display: false }, ticks: { color: '#475569', font: { size: 11 } } },
                y: { beginAtZero: true, ticks: { precision: 0, color: '#475569', font: { size: 11 } }, grid: { color: '#f1f5f9' } },
              },
        },
      },
    };
  }

  function renderChart() {
    const canvas = document.getElementById('reporte-chart-canvas');
    const emptyBox = document.getElementById('reporte-chart-empty');
    const subEl = document.getElementById('reporte-chart-subtitle');
    if (!canvas || typeof window.Chart === 'undefined') return;

    if (chartInstance) {
      chartInstance.destroy();
      chartInstance = null;
    }

    const built = construirConfigGrafica(reporteActual, datosActuales?.filas || []);
    if (!built) {
      canvas.classList.add('hidden');
      emptyBox?.classList.remove('hidden');
      if (subEl) subEl.textContent = 'Sin datos suficientes para graficar';
      return;
    }

    canvas.classList.remove('hidden');
    emptyBox?.classList.add('hidden');
    if (subEl) subEl.textContent = built.subtitle;

    chartInstance = new window.Chart(canvas.getContext('2d'), built.config);
  }

  function descargarPNG() {
    if (!chartInstance) {
      window.CampusFindLayout.showToast('No hay gráfica activa para descargar.', 'info');
      return;
    }
    const url = chartInstance.toBase64Image('image/png', 1);
    const a = document.createElement('a');
    a.href = url;
    a.download = `grafica-reporte-${String(reporteActual).padStart(2, '0')}.png`;
    document.body.appendChild(a);
    a.click();
    a.remove();
    window.CampusFindLayout.showToast(`Gráfica del Reporte #${reporteActual} descargada en PNG.`, 'success');
  }

  function exportarCSV() {
    if (!datosActuales || !Array.isArray(datosActuales.filas)) return;
    const cols = datosActuales.columnas || [];
    const limpiar = (v) => `"${String(v ?? '').replace(/"/g, '""')}"`;
    const filas = datosActuales.filas.map((obj) => Object.values(obj).map(limpiar).join(','));
    const csv = [cols.map(limpiar).join(','), ...filas].join('\r\n');
    const blob = new Blob(['\uFEFF' + csv], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `reporte-${String(reporteActual).padStart(2, '0')}-${new Date().toISOString().split('T')[0]}.csv`;
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(url);
    window.CampusFindLayout.showToast(`Reporte #${reporteActual} exportado a CSV.`, 'success');
  }

  function imprimirReporte() {
    if (!datosActuales) return;
    const win = window.open('', '_blank', 'width=980,height=760');
    if (!win) {
      window.CampusFindLayout.showToast('Permite ventanas emergentes para imprimir el reporte.', 'info');
      return;
    }

    const chartImg = chartInstance ? chartInstance.toBase64Image('image/png', 1) : '';
    const cols = datosActuales.columnas || [];
    const filasHtml = (datosActuales.filas || [])
      .map(
        (f) =>
          `<tr>${Object.values(f)
            .map((v) => `<td>${esc(v)}</td>`)
            .join('')}</tr>`
      )
      .join('');

    win.document.write(`
      <!doctype html>
      <html lang="es">
      <head>
        <meta charset="UTF-8" />
        <title>${esc(datosActuales.titulo)} - Campus Find UGB Usulután</title>
        <style>
          body { font-family: 'Segoe UI', Arial, sans-serif; margin: 28px; color: #0f172a; }
          .head { border-bottom: 3px solid #1d4ed8; padding-bottom: 12px; margin-bottom: 18px; display: flex; justify-content: space-between; align-items: center; }
          h1 { margin: 0; font-size: 18px; color: #1e3a8a; }
          p { margin: 4px 0 0; font-size: 12px; color: #475569; }
          .chart-box { border: 1px solid #e2e8f0; border-radius: 10px; padding: 14px; margin-bottom: 18px; text-align: center; background: #fff; }
          .chart-box img { max-width: 100%; max-height: 290px; object-fit: contain; }
          table { width: 100%; border-collapse: collapse; margin-top: 10px; font-size: 12px; }
          th, td { border: 1px solid #cbd5e1; padding: 8px 10px; text-align: left; }
          th { background: #f1f5f9; font-weight: 700; }
          @media print { .no-print { display: none; } }
        </style>
      </head>
      <body>
        <div class="head">
          <div>
            <h1>${esc(datosActuales.titulo)}</h1>
            <p>Campus Find — UGB Centro Regional Usulután • Motor: C# ASP.NET Core + Microsoft SQL Server (3FN)</p>
          </div>
          <div style="text-align:right;font-size:12px;">
            <strong>Nivel:</strong> ${esc(datosActuales.nivel)}<br/>
            <strong>Generado:</strong> ${new Date().toLocaleString('es-ES')}
          </div>
        </div>
        ${chartImg ? `<div class="chart-box"><img src="${chartImg}" alt="Gráfica del reporte" /></div>` : ''}
        <table>
          <thead><tr>${cols.map((c) => `<th>${esc(c)}</th>`).join('')}</tr></thead>
          <tbody>${filasHtml || '<tr><td colspan="10">Sin registros para mostrar.</td></tr>'}</tbody>
        </table>
        <div class="no-print" style="margin-top:24px;text-align:center;">
          <button onclick="window.print()" style="padding:10px 20px;background:#1d4ed8;color:#fff;border:none;border-radius:8px;font-weight:700;cursor:pointer;">Imprimir / Guardar PDF</button>
        </div>
      </body>
      </html>
    `);
    win.document.close();
  }

  function renderUI() {
    const root = document.getElementById('reportes-root');
    if (!root) return;

    const basicos = catalogo.filter((r) => r.nivel === 'Básico');
    const avanzados = catalogo.filter((r) => r.nivel === 'Avanzado');

    const renderBtn = (r) => {
      const active = r.id === reporteActual;
      return `
        <button
          type="button"
          data-report-id="${r.id}"
          class="w-full text-left px-3.5 py-2.5 rounded-xl border text-xs transition-all cursor-pointer ${
            active
              ? 'bg-blue-700 text-white border-blue-700 shadow-sm font-bold'
              : 'bg-white text-slate-700 border-slate-200 hover:border-blue-300 hover:bg-blue-50/40 font-medium'
          }"
        >
          <div class="flex items-center justify-between gap-2">
            <span class="min-w-0 leading-snug">#${r.id} ${esc(r.titulo)}</span>
            <span class="shrink-0 text-[10px] px-1.5 py-0.5 rounded-md ${
              active ? 'bg-blue-600 text-blue-100' : r.nivel === 'Avanzado' ? 'bg-purple-100 text-purple-700' : 'bg-emerald-100 text-emerald-700'
            }">${esc(r.nivel)}</span>
          </div>
        </button>
      `;
    };

    const meta = catalogo.find((r) => r.id === reporteActual);

    const chartTypeBtn = (key, label) => `
      <button
        type="button"
        data-chart-type="${key}"
        class="px-2.5 py-1 rounded-lg text-[11px] font-bold transition-colors cursor-pointer ${
          tipoGraficaOverride === key
            ? 'bg-blue-700 text-white'
            : 'bg-slate-100 text-slate-600 hover:bg-slate-200'
        }"
      >${label}</button>
    `;

    root.innerHTML = `
      <div class="cf-reportes-layout">
        <aside class="cf-reportes-sidebar space-y-4">
          <div class="bg-white rounded-2xl border border-slate-200 shadow-xs p-4 space-y-3">
            <div class="flex items-center justify-between">
              <h2 class="text-xs font-extrabold uppercase tracking-wider text-emerald-700">5 Reportes Básicos</h2>
              <span class="text-[11px] font-bold text-slate-400">1–5</span>
            </div>
            <div class="space-y-1.5">${basicos.map(renderBtn).join('')}</div>
          </div>

          <div class="bg-white rounded-2xl border border-slate-200 shadow-xs p-4 space-y-3">
            <div class="flex items-center justify-between">
              <h2 class="text-xs font-extrabold uppercase tracking-wider text-purple-700">5 Reportes Avanzados (4+ Tablas)</h2>
              <span class="text-[11px] font-bold text-slate-400">6–10</span>
            </div>
            <div class="space-y-1.5">${avanzados.map(renderBtn).join('')}</div>
          </div>
        </aside>

        <section class="cf-reportes-main space-y-4">
          <div class="bg-white rounded-2xl border border-slate-200 shadow-xs p-5 space-y-4">
            <div class="flex flex-wrap items-start justify-between gap-3">
              <div class="min-w-0 flex-1">
                <div class="flex items-center gap-2 mb-1">
                  <span class="px-2 py-0.5 rounded-full text-[11px] font-bold ${
                    meta?.nivel === 'Avanzado' ? 'bg-purple-100 text-purple-800' : 'bg-emerald-100 text-emerald-800'
                  }">${esc(meta?.nivel || '')}</span>
                  <span class="text-[11px] text-slate-500 font-medium">Tablas: ${esc(meta?.tablas || '')}</span>
                </div>
                <h2 class="text-lg sm:text-xl font-extrabold text-slate-900">${esc(datosActuales?.titulo || meta?.titulo || '')}</h2>
                <p class="text-xs text-slate-500 mt-0.5">${esc(meta?.descripcion || '')}</p>
              </div>
              <div class="flex flex-wrap items-center gap-2 shrink-0">
                <button id="btn-export-png" type="button" class="inline-flex items-center gap-1.5 px-3 py-2 rounded-xl bg-indigo-600 hover:bg-indigo-700 text-white text-xs font-bold cursor-pointer">
                  <i data-lucide="image" class="w-3.5 h-3.5"></i>
                  <span>PNG</span>
                </button>
                <button id="btn-export-csv" type="button" class="inline-flex items-center gap-1.5 px-3 py-2 rounded-xl bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-bold cursor-pointer">
                  <i data-lucide="download" class="w-3.5 h-3.5"></i>
                  <span>CSV</span>
                </button>
                <button id="btn-print-rep" type="button" class="inline-flex items-center gap-1.5 px-3 py-2 rounded-xl bg-blue-700 hover:bg-blue-800 text-white text-xs font-bold cursor-pointer">
                  <i data-lucide="printer" class="w-3.5 h-3.5"></i>
                  <span>Imprimir / PDF</span>
                </button>
              </div>
            </div>

            <!-- Tarjeta de Gráfica Dinámica Chart.js -->
            <div class="cf-reportes-chart-card bg-slate-50/70 rounded-2xl border border-slate-200 p-4 space-y-3">
              <div class="flex flex-wrap items-center justify-between gap-2">
                <div>
                  <span class="text-xs font-extrabold text-slate-800">Visualización Gráfica Interactiva</span>
                  <p id="reporte-chart-subtitle" class="text-[11px] text-slate-500"></p>
                </div>
                <div class="flex items-center gap-1">
                  ${chartTypeBtn('auto', 'Auto')}
                  ${chartTypeBtn('bar', 'Barras')}
                  ${chartTypeBtn('doughnut', 'Dona')}
                  ${chartTypeBtn('line', 'Línea')}
                </div>
              </div>
              <div class="cf-reportes-chart-box bg-white rounded-xl border border-slate-100 p-3">
                <canvas id="reporte-chart-canvas"></canvas>
                <div id="reporte-chart-empty" class="hidden h-full flex items-center justify-center text-xs text-slate-400">
                  No hay datos para graficar con el filtro actual.
                </div>
              </div>
            </div>

            <div class="flex items-center gap-3">
              <div class="relative flex-1">
                <i data-lucide="search" class="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2"></i>
                <input
                  id="input-filtro-reporte"
                  type="text"
                  value="${esc(textoFiltro)}"
                  placeholder="Filtrar resultados de este reporte en vivo..."
                  class="w-full pl-9 pr-3 py-2 text-sm border border-slate-300 rounded-xl focus:outline-none focus:ring-2 focus:ring-blue-500"
                />
              </div>
              <span class="text-xs font-bold text-slate-600 bg-slate-100 px-3 py-2 rounded-xl">
                ${datosActuales?.total ?? 0} fila(s)
              </span>
            </div>

            <div class="overflow-x-auto border border-slate-200 rounded-xl">
              <table class="w-full text-left border-collapse text-xs sm:text-sm">
                <thead class="bg-slate-50 text-slate-600 uppercase text-[11px] font-bold">
                  <tr>
                    ${(datosActuales?.columnas || []).map((c) => `<th class="px-3.5 py-3 border-b border-slate-200">${esc(c)}</th>`).join('')}
                  </tr>
                </thead>
                <tbody class="divide-y divide-slate-100">
                  ${
                    datosActuales?.filas?.length
                      ? datosActuales.filas
                          .map(
                            (fila) => `
                            <tr class="hover:bg-blue-50/40 transition-colors">
                              ${Object.values(fila)
                                .map((v) => `<td class="px-3.5 py-2.5 text-slate-700">${esc(v)}</td>`)
                                .join('')}
                            </tr>
                          `
                          )
                          .join('')
                      : `<tr><td colspan="10" class="px-4 py-8 text-center text-slate-400">No hay registros que coincidan con el filtro.</td></tr>`
                  }
                </tbody>
              </table>
            </div>
          </div>
        </section>
      </div>
    `;

    root.querySelectorAll('[data-report-id]').forEach((btn) => {
      btn.addEventListener('click', () => {
        reporteActual = Number(btn.getAttribute('data-report-id'));
        textoFiltro = '';
        tipoGraficaOverride = 'auto';
        cargarReporte(reporteActual);
      });
    });

    root.querySelectorAll('[data-chart-type]').forEach((btn) => {
      btn.addEventListener('click', () => {
        tipoGraficaOverride = btn.getAttribute('data-chart-type') || 'auto';
        renderUI();
      });
    });

    document.getElementById('btn-export-png')?.addEventListener('click', descargarPNG);
    document.getElementById('btn-export-csv')?.addEventListener('click', exportarCSV);
    document.getElementById('btn-print-rep')?.addEventListener('click', imprimirReporte);

    const inputFiltro = document.getElementById('input-filtro-reporte');
    if (inputFiltro) {
      inputFiltro.addEventListener('input', (e) => {
        textoFiltro = e.target.value;
        clearTimeout(timer);
        timer = setTimeout(() => cargarReporte(reporteActual), 220);
      });
    }

    renderChart();
    window.CampusFindLayout.refreshIcons();
  }

  async function cargarReporte(num) {
    try {
      datosActuales = await window.CampusFindAPI.reportes.obtener(num, textoFiltro);
      renderUI();
    } catch (err) {
      const root = document.getElementById('reportes-root');
      if (root) {
        root.innerHTML = `<div class="bg-rose-50 border border-rose-200 text-rose-800 rounded-2xl p-6 text-sm font-medium">${esc(err.message)} — Asegúrate de ejecutar el backend C# (<code>dotnet run --project backend-csharp</code>).</div>`;
      }
    }
  }

  async function init() {
    window.CampusFindLayout.renderNavbar('reportes');
    window.CampusFindLayout.renderFooter();
    try {
      const res = await window.CampusFindAPI.reportes.listar();
      catalogo = res.reportes || [];
      await cargarReporte(1);
    } catch (err) {
      const root = document.getElementById('reportes-root');
      if (root) {
        root.innerHTML = `<div class="bg-amber-50 border border-amber-200 text-amber-900 rounded-2xl p-6 text-sm">
          <strong>Backend C# + SQL Server requerido para el módulo de 10 Reportes:</strong><br/>
          ${esc(err.message)}<br/>
          Ejecuta <code>dotnet run --project backend-csharp</code> en tu terminal para activar los 10 reportes sobre SQL Server.
        </div>`;
      }
    }
  }

  document.addEventListener('DOMContentLoaded', init);
})();
