'use strict';
(() => {
  const form = document.getElementById('toy-creator');
  const svg = document.getElementById('toy-render');
  if (!form || !svg) return;

  const shapeCosts = JSON.parse(form.dataset.shapes || '{}');
  const sizeCosts = JSON.parse(form.dataset.sizes || '{}');
  const materialCosts = JSON.parse(form.dataset.materials || '{}');
  const base = Number(form.dataset.base || 690);
  const fields = Object.fromEntries(['Shape', 'Color', 'Material', 'Size'].map(key => [key, form.querySelector(`[name="${key}"]`)]));
  const inscriptionField = form.querySelector('[name="Inscription"]');
  const renderParts = {
    main: document.getElementById('toy-main'),
    clip: document.getElementById('toy-clip-path'),
    border: document.getElementById('toy-inner-border'),
    wood: document.getElementById('toy-wood-layer'),
    glass: document.getElementById('toy-glass-layer'),
    snowflake: document.getElementById('toy-snowflake'),
    ginger: document.getElementById('toy-ginger-details'),
    inscription: document.getElementById('toy-inscription-visual'),
    scale: document.getElementById('toy-scale-group'),
    note: document.getElementById('toy-scene-note'),
    price: document.getElementById('toy-price'),
    orderPrice: document.getElementById('toy-price-order')
  };

  const makeStar = () => {
    const pts = [];
    for (let i = 0; i < 10; i++) {
      const a = (-90 + i * 36) * Math.PI / 180;
      const r = i % 2 === 0 ? 151 : 72;
      pts.push([210 + Math.cos(a) * r, 234 + Math.sin(a) * r]);
    }
    return `M ${pts.map(p => p.map(v => v.toFixed(2)).join(' ')).join(' L ')} Z`;
  };
  const paths = {
    'Шар': 'M210 108 A123 123 0 1 1 209.99 108 Z',
    'Звезда': makeStar(),
    'Сердце': 'M210 367 C171 340 88 276 77 208 C66 145 111 112 163 137 C185 148 197 165 210 185 C223 165 235 148 257 137 C309 112 354 145 343 208 C332 276 249 340 210 367 Z',
    'Пряник': 'M210 100 C174 100 155 122 155 151 C155 170 164 186 179 196 L123 179 C103 174 84 185 79 204 C73 225 86 242 107 248 L150 260 L134 298 L106 332 C91 350 93 372 112 384 C132 396 150 386 164 368 L194 330 L210 338 L226 330 L256 368 C270 386 288 396 308 384 C327 372 329 350 314 332 L286 298 L270 260 L313 248 C334 242 347 225 341 204 C336 185 317 174 297 179 L241 196 C256 186 265 170 265 151 C265 122 246 100 210 100 Z'
  };
  const colors = {'Красный':'#bb4d44','Зелёный':'#527e60','Золотой':'#c7a15f','Белый':'#e6e3d6','Синий':'#4d7291'};
  const edges = {'Красный':'#833931','Зелёный':'#395c46','Золотой':'#98763d','Белый':'#aba695','Синий':'#35556e'};
  const scaleSizes = {'Маленький':.80,'Средний':1,'Большой':1.16};

  function update() {
    const shape = fields.Shape.value;
    const color = fields.Color.value;
    const material = fields.Material.value;
    const size = fields.Size.value;
    const inscription = inscriptionField.value.trim();
    const path = paths[shape] || paths['Шар'];
    for (const element of [renderParts.main, renderParts.clip, renderParts.border]) element.setAttribute('d', path);
    renderParts.main.setAttribute('fill', colors[color] || colors['Красный']);
    renderParts.main.setAttribute('stroke', edges[color] || edges['Красный']);
    renderParts.scale.setAttribute('transform', `translate(210 222) scale(${scaleSizes[size] || 1}) translate(-210 -222)`);
    renderParts.wood.setAttribute('opacity', material === 'Дерево' ? '.72' : '0');
    renderParts.glass.setAttribute('opacity', material === 'Стекло' ? '.8' : '0');
    renderParts.snowflake.setAttribute('display', shape === 'Пряник' ? 'none' : 'inline');
    renderParts.ginger.setAttribute('display', shape === 'Пряник' ? 'inline' : 'none');
    renderParts.inscription.textContent = inscription.length > 22 ? `${inscription.slice(0, 21)}…` : inscription;
    renderParts.inscription.setAttribute('y', shape === 'Пряник' ? '287' : '286');
    renderParts.inscription.setAttribute('font-size', inscription.length > 15 ? '13' : '17');
    renderParts.note.textContent = `${shape} · ${material.toLowerCase()} · ${color.toLowerCase()}`;
    const price = base + (Number(shapeCosts[shape]) || 0) + (Number(sizeCosts[size]) || 0) +
      (Number(materialCosts[material]) || 0) + (inscription ? 120 : 0);
    const label = price.toLocaleString('ru-RU') + ' ₽';
    renderParts.price.textContent = label;
    renderParts.orderPrice.textContent = label;
    for (const [key, input] of Object.entries(fields)) {
      form.querySelectorAll(`[data-choice-group="${key}"] [data-choice-value]`).forEach(button => {
        button.setAttribute('aria-pressed', String(button.dataset.choiceValue === input.value));
      });
    }
    svg.setAttribute('aria-label', `Игрушка: ${shape}, цвет ${color}, материал ${material}, размер ${size}` + (inscription ? `, надпись ${inscription}` : ''));
  }

  form.querySelectorAll('[data-choice-group] [data-choice-value]').forEach(button => {
    button.addEventListener('click', () => {
      const group = button.closest('[data-choice-group]');
      if (!group) return;
      const input = fields[group.dataset.choiceGroup];
      if (!input) return;
      input.value = button.dataset.choiceValue;
      update();
    });
  });
  inscriptionField.addEventListener('input', update);
  update();
})();
