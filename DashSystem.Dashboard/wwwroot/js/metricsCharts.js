window.dashCharts = (() => {
  const charts = {};

  function createLineChart(canvasId, datasets, yMax) {
    const canvas = document.getElementById(canvasId);
    if (!canvas) {
      return;
    }

    if (charts[canvasId]) {
      return;
    }

    charts[canvasId] = new Chart(canvas, {
      type: "line",
      data: {
        labels: [],
        datasets: datasets.map(d => ({
          label: d.label,
          data: [],
          borderColor: d.borderColor,
          backgroundColor: d.backgroundColor,
          tension: 0.25,
          fill: false,
          pointRadius: 0
        }))
      },
      options: {
        responsive: true,
        animation: false,
        scales: {
          y: {
            beginAtZero: true,
            suggestedMax: yMax ?? undefined
          }
        },
        plugins: {
          legend: {
            display: true
          }
        }
      }
    });
  }

  function setData(canvasId, labels, datasetsData) {
    const chart = charts[canvasId];
    if (!chart) {
      return;
    }

    chart.data.labels = labels;
    for (let i = 0; i < datasetsData.length; i++) {
      if (!chart.data.datasets[i]) {
        continue;
      }
      chart.data.datasets[i].data = datasetsData[i];
    }

    chart.update("none");
  }

  return {
    createLineChart,
    setData
  };
})();
