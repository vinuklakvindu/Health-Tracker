// Behaviour shared by all pages. No inline scripts are used, so the security policy can block them.
(() => {
  'use strict';

  const css = name => getComputedStyle(document.documentElement).getPropertyValue(name).trim();

  // Menu on small screens
  const menuButton = document.querySelector('[data-menu]');
  const rail = document.querySelector('.rail');
  menuButton?.addEventListener('click', event => {
    event.stopPropagation();
    menuButton.setAttribute('aria-expanded', String(rail.classList.toggle('open')));
  });
  const closeMenu = () => {
    if (!rail?.classList.contains('open')) return;
    rail.classList.remove('open');
    menuButton.setAttribute('aria-expanded', 'false');
  };
  document.addEventListener('click', event => { if (!rail?.contains(event.target)) closeMenu(); });
  document.addEventListener('keydown', event => { if (event.key === 'Escape') closeMenu(); });

  // Ask before anything that can't be undone
  document.addEventListener('submit', event => {
    const form = event.target, question = form.dataset.confirm;
    if (!question) return;
    event.preventDefault();
    const box = document.createElement('dialog');
    const text = document.createElement('p'), actions = document.createElement('div');
    const no = document.createElement('button'), yes = document.createElement('button');
    text.id = 'question';
    text.textContent = question;
    box.setAttribute('aria-labelledby', text.id);
    actions.className = 'row-actions';
    no.className = 'button';
    no.textContent = 'Go back';
    yes.className = 'button button-danger';
    yes.textContent = event.submitter?.textContent.trim() || 'Continue';
    no.addEventListener('click', () => box.close());
    yes.addEventListener('click', () => { yes.disabled = true; form.submit(); });
    box.addEventListener('close', () => box.remove());
    actions.append(no, yes);
    box.append(text, actions);
    document.body.append(box);
    box.showModal();
  });

  document.querySelectorAll('[data-print]').forEach(b => b.addEventListener('click', () => window.print()));
  document.querySelectorAll('[data-auto-submit]').forEach(s => s.addEventListener('change', () => s.form.submit()));

  // Show only the fields that belong to the chosen role
  const roleInputs = document.querySelectorAll('[data-role-choice]');
  const showRoleFields = () => {
    const chosen = [...roleInputs].find(i => i.type !== 'radio' || i.checked)?.value;
    document.querySelectorAll('[data-role-fields]').forEach(group => {
      const visible = group.dataset.roleFields === chosen;
      group.hidden = !visible;
      group.querySelectorAll('input, select, textarea').forEach(i => { i.disabled = !visible; });
    });
  };
  if (roleInputs.length) {
    roleInputs.forEach(i => i.addEventListener('change', showRoleFields));
    showRoleFields();
  }

  // Minutes: plus and minus buttons, a slider and quick choices all change the same field
  const announce = input => input.dispatchEvent(new Event('input', { bubbles: true }));
  document.querySelectorAll('[data-amount]').forEach(group => {
    const input = group.querySelector('input[type=number]'), slider = group.querySelector('input[type=range]');
    const quick = [...group.querySelectorAll('[data-set]')];
    const show = () => {
      slider.value = input.value || 0;
      slider.style.setProperty('--fill', `${100 * (slider.value - slider.min) / (slider.max - slider.min)}%`);
      quick.forEach(b => b.setAttribute('aria-pressed', String(b.dataset.set === input.value)));
    };
    const set = value => { input.value = Math.min(600, Math.max(1, value)); announce(input); };
    slider.addEventListener('input', () => set(Number(slider.value)));
    quick.forEach(b => b.addEventListener('click', () => set(Number(b.dataset.set))));
    group.querySelectorAll('[data-step]').forEach(b => b.addEventListener('click', () => set((Number(input.value) || 0) + Number(b.dataset.step))));
    input.addEventListener('input', show);
    show();
  });

  // Workout form: the calorie estimate follows the type, effort and minutes. The server makes the final estimate.
  document.querySelectorAll('[data-estimate]').forEach(out => {
    const form = out.closest('form'), own = form.elements['Form.CaloriesBurned'], saved = own.value;
    const text = form.querySelector('[data-estimate-text]');
    const show = () => {
      const type = form.querySelector('[name="Form.Category"]:checked'), effort = [...form.querySelectorAll('[name="Form.Intensity"]')].findIndex(i => i.checked);
      const mine = own.value !== '' && own.value !== saved;
      const estimate = Number(type?.dataset.rates.split(' ')[effort] ?? 0) * (Number(form.elements['Form.DurationMinutes'].value) || 0);
      out.textContent = Math.round(mine ? Number(own.value) : estimate).toLocaleString('en');
      text.textContent = mine ? 'Your own number' : 'Estimated from your weight';
    };
    form.addEventListener('input', show);
    show();
  });

  // Meal form: protein and carbs have 4 kcal a gram, fat has 9
  document.querySelectorAll('[data-mix]').forEach(box => {
    const form = box.closest('form'), bars = box.querySelectorAll('.mix i'), text = box.querySelector('p'), use = box.querySelector('button');
    const total = () => ['ProteinGrams', 'CarbsGrams', 'FatGrams'].map((n, i) => (Number(form.elements['Form.' + n].value) || 0) * (i === 2 ? 9 : 4));
    const show = () => {
      const parts = total(), sum = parts.reduce((a, b) => a + b, 0);
      bars.forEach((bar, i) => { bar.style.width = sum ? `${100 * parts[i] / sum}%` : '0'; });
      text.textContent = sum ? `These add up to ${sum.toLocaleString('en')} kcal.` : 'Optional. Add grams to see what the meal is made of.';
      use.hidden = !sum || String(sum) === form.elements['Form.Calories'].value;
    };
    use.addEventListener('click', () => { const c = form.elements['Form.Calories']; c.value = total().reduce((a, b) => a + b, 0); announce(c); });
    form.addEventListener('input', show);
    show();
  });

  // Measurement form: BMI is weight divided by height in metres squared
  document.querySelectorAll('[data-bmi]').forEach(out => {
    const weight = out.closest('form').elements['Form.WeightKg'], metres = Number(out.dataset.bmi) / 100;
    const show = () => { const bmi = Number(weight.value) / (metres * metres); out.textContent = bmi >= 8 && bmi < 120 ? bmi.toFixed(1) : '-'; };
    weight.addEventListener('input', show);
    show();
  });

  // Start page: the line under "One day" fills as the visitor scrolls, and each step lights up when it is reached
  const day = document.querySelector('[data-day] ol');
  if (day) {
    const steps = [...day.children], still = matchMedia('(prefers-reduced-motion: reduce)').matches;
    const show = () => {
      const box = day.getBoundingClientRect(), stacked = getComputedStyle(day).gridTemplateColumns.split(' ').length < 4;
      const at = still ? 1 : Math.max(0, Math.min(1, (innerHeight * .82 - box.top) / (innerHeight * .5)));
      day.style.setProperty('--at', at);
      steps.forEach((step, i) => step.classList.toggle('on', still || (stacked ? step.getBoundingClientRect().top < innerHeight * .78 : at > i / 4 + .02)));
    };
    addEventListener('scroll', show, { passive: true });
    addEventListener('resize', show);
    show();
  }

  // Add and remove lines in the plan editors
  document.querySelectorAll('[data-editor]').forEach(editor => {
    const rows = editor.querySelector('[data-rows]');
    const template = editor.querySelector('template');
    let next = rows.children.length;
    editor.querySelector('[data-add]').addEventListener('click', () => {
      const holder = document.createElement('div');
      holder.innerHTML = template.innerHTML.replaceAll('__i__', String(next++));
      const row = holder.firstElementChild;
      // A new exercise usually belongs to the same day as the one above it
      const lastDay = rows.lastElementChild?.querySelector('[data-copy]');
      const newDay = row.querySelector('[data-copy]');
      if (lastDay && newDay) newDay.value = lastDay.value;
      rows.append(row);
      row.querySelector('input:not([type=hidden]), select').focus();
    });
    rows.addEventListener('click', event => {
      if (event.target.closest('[data-remove]')) event.target.closest('.editor-row').remove();
    });
  });

  // Charts: each <canvas data-chart> has its values in the JSON element next to it
  if (window.Chart) {
    Chart.defaults.font.family = css('--body');
    Chart.defaults.color = css('--ink-soft');
    Chart.defaults.animation = matchMedia('(prefers-reduced-motion: reduce)').matches ? false : { duration: 700, easing: 'easeOutQuart' };

    document.querySelectorAll('canvas[data-chart]').forEach(canvas => {
      const data = JSON.parse(document.getElementById(canvas.dataset.chart).textContent);
      const isLine = data.type === 'line';
      const datasets = data.series.map(series => ({
        label: series.name,
        data: series.values,
        borderColor: css(series.color),
        backgroundColor: css(series.color),
        fill: isLine ? { target: 'start', above: css(series.color) + '14' } : false,
        borderWidth: isLine ? 2.5 : 0,
        pointRadius: isLine ? 0 : undefined,
        pointHoverRadius: 5,
        pointStyle: isLine ? 'line' : 'rect',
        tension: .35,
        cubicInterpolationMode: 'monotone',
        borderRadius: data.stacked ? 3 : 8,
        borderSkipped: false,
        maxBarThickness: 24
      }));
      if (data.target) datasets.push({
        type: 'line', label: data.targetName, data: data.labels.map(() => data.target),
        borderColor: css('--ink'), backgroundColor: css('--ink'), borderDash: [5, 5], borderWidth: 1.5, pointStyle: 'line', pointRadius: 0, pointHoverRadius: 0
      });
      new Chart(canvas, {
        type: data.type,
        data: { labels: data.labels, datasets },
        options: {
          maintainAspectRatio: false,
          // Only heights move, so nothing slides in from the side
          animations: { numbers: { type: 'number', properties: ['y', 'base', 'height'] } },
          interaction: { mode: 'index', intersect: false },
          plugins: {
            legend: { display: datasets.length > 1, position: 'top', align: 'start', labels: { usePointStyle: true, boxHeight: 8 } },
            tooltip: { backgroundColor: css('--ink'), padding: 12, cornerRadius: 12, boxPadding: 6, callbacks: { label: item => `${item.dataset.label}: ${item.formattedValue} ${data.unit}`.trim() } }
          },
          scales: {
            x: { stacked: data.stacked, grid: { display: false }, ticks: { maxTicksLimit: 8, maxRotation: 0 } },
            y: { stacked: data.stacked, beginAtZero: !isLine, grace: isLine ? '10%' : 0, grid: { color: css('--line') }, border: { display: false }, ticks: { maxTicksLimit: 5, precision: isLine ? undefined : 0 } }
          }
        }
      });
    });
  }

  // Keep the bell up to date and show new notifications as they arrive
  const bell = document.querySelector('[data-bell]');
  if (bell) {
    const counter = bell.querySelector('.bell-count');
    let lastSeen = null;
    const check = async () => {
      try {
        const response = await fetch(bell.dataset.bell, { headers: { Accept: 'application/json' } });
        if (!response.ok || response.redirected) return;
        const { count, latest } = await response.json();
        counter.textContent = count;
        counter.hidden = count === 0;
        if (lastSeen !== null && latest && latest.id > lastSeen) showToast(latest);
        lastSeen = Math.max(lastSeen ?? 0, latest?.id ?? 0);
      } catch {
        // Offline for a moment. The next check tries again.
      }
    };
    const showToast = item => {
      document.querySelector('.toast')?.remove();
      const toast = document.createElement('div');
      toast.className = 'toast';
      toast.setAttribute('role', 'status');
      const title = document.createElement('strong');
      title.textContent = item.title;
      const text = document.createElement('p');
      text.textContent = item.message;
      const link = document.createElement('a');
      link.href = bell.href;
      link.textContent = 'Open notifications';
      toast.append(title, text, link);
      document.body.append(toast);
      setTimeout(() => toast.remove(), 8000);
    };
    check();
    setInterval(check, 60000);
  }
})();
