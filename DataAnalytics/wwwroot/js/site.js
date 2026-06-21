const charts = {};

document.addEventListener('DOMContentLoaded', () => {
  document.querySelectorAll('.data-table').forEach(table => new DataTable(table));
  const themeToggle = document.getElementById('themeToggle');
  themeToggle?.addEventListener('click', () => {
    const html = document.documentElement;
    html.dataset.bsTheme = html.dataset.bsTheme === 'dark' ? 'light' : 'dark';
  });
});

function destroyChart(id) {
  if (charts[id]) {
    charts[id].destroy();
  }
}

function chartLabels(data) {
  return data.map(x => x.Label ?? x.label);
}

function chartValues(data) {
  return data.map(x => x.Value ?? x.value);
}

function renderLineChart(id, data, label) {
  const canvas = document.getElementById(id);
  if (!canvas) return;
  destroyChart(id);
  charts[id] = new Chart(canvas, {
    type: 'line',
    data: { labels: chartLabels(data), datasets: [{ label, data: chartValues(data), borderColor: '#2563eb', backgroundColor: 'rgba(37, 99, 235, .16)', fill: true, tension: .35 }] },
    options: { responsive: true, plugins: { legend: { display: false } } }
  });
}

function renderBarChart(id, data, label) {
  const canvas = document.getElementById(id);
  if (!canvas) return;
  destroyChart(id);
  charts[id] = new Chart(canvas, {
    type: 'bar',
    data: { labels: chartLabels(data), datasets: [{ label, data: chartValues(data), backgroundColor: '#0f766e' }] },
    options: { responsive: true, plugins: { legend: { display: false } } }
  });
}

function renderPieChart(id, data) {
  const canvas = document.getElementById(id);
  if (!canvas) return;
  destroyChart(id);
  charts[id] = new Chart(canvas, {
    type: 'doughnut',
    data: { labels: chartLabels(data), datasets: [{ data: chartValues(data), backgroundColor: ['#2563eb', '#0f766e', '#f59e0b', '#dc2626', '#7c3aed', '#475569'] }] }
  });
}

function renderScatterChart(id, data) {
  const canvas = document.getElementById(id);
  if (!canvas) return;
  destroyChart(id);
  charts[id] = new Chart(canvas, {
    type: 'scatter',
    data: { datasets: [{ label: 'Profit vs Revenue', data: data.map(x => ({ x: x.X ?? x.x, y: x.Y ?? x.y })), backgroundColor: '#dc2626' }] }
  });
}

function renderBuilderChart(id, data, type) {
  if (type === 'line') return renderLineChart(id, data, 'Value');
  if (type === 'pie' || type === 'doughnut') return renderPieChart(id, data);
  return renderBarChart(id, data, 'Value');
}
