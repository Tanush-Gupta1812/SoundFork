// The scene scripts of the HTML version (one per animated section), unchanged.
// Each measures its section and sets CSS custom properties; the animation itself is CSS (styles/scenes/).
export function startScenes() {
  const motionKit = window.motionKit;

  // scene-script:opening
  motionKit.scene('opening', () => {
    const band = document.querySelector('#opening .op-band');
    const track = band.querySelector('.op-band__track');
    [...track.children].forEach(item => {
      const copy = item.cloneNode(true);
      copy.setAttribute('aria-hidden', 'true');
      track.append(copy);
    });
    band.classList.add('is-running');
  });

  // scene-script:fine
  motionKit.scene('fine', () => {
    const wall = document.querySelector('#words .wd-wall');
    const cells = [...wall.querySelectorAll('.wd-cell')];
    cells.forEach(cell => {
      const face = document.createElement('span');
      face.className = 'wd-cell__fine m-text-4';
      face.setAttribute('aria-hidden', 'true');
      face.textContent = wall.dataset.face;
      cell.append(face);
    });
    motionKit.measure(() => {
      const first = cells.findIndex(cell => cell.offsetTop !== cells[0].offsetTop);
      const columns = first < 0 ? cells.length : first;
      const distance = index => Math.hypot(index % columns + 0.5, Math.floor(index / columns) + 0.5);
      const range = distance(cells.length - 1) - distance(0) || 1;
      cells.forEach((cell, index) => motionKit.set(cell, { '--words-at': 0.62 * (distance(index) - distance(0)) / range }));
    });
  });

  // scene-script:ledger
  motionKit.scene('ledger', () => {
    const ledger = document.querySelector('#course .cr-ledger');
    const rows = [...ledger.querySelectorAll('.cr-row')];
    const arm = document.createElement('span');
    arm.className = 'cr-arm';
    arm.setAttribute('aria-hidden', 'true');
    ledger.prepend(arm);
    let tops = [], heights = [], at = 0, lit = -2;
    const place = () => motionKit.set(arm, { translate: `0px ${tops[at]}px`, scale: `1 ${heights[at] / 100}` });
    motionKit.measure(() => {
      tops = rows.map(row => row.offsetTop);
      heights = rows.map(row => row.offsetHeight);
      arm.style.transition = 'none';
      place();
      arm.getBoundingClientRect();
      arm.style.transition = '';
    });
    motionKit.track(ledger, 'top 64%', 'bottom 40%', () => {
      const box = ledger.getBoundingClientRect();
      const start = Math.round(box.top + scrollY - innerHeight * 0.64), end = Math.round(box.bottom + scrollY - innerHeight * 0.4);
      const progress = Math.min(1, Math.max(0, (scrollY - start) / (end - start)));
      const index = Math.min(rows.length - 1, Math.floor(progress * rows.length));
      motionKit.set(arm, { transform: `scaleX(${Math.max(0, Math.min(1, progress / 0.06, (1 - progress) / 0.06))})` });
      if (index !== at) { at = index; place(); }
      const on = progress > 0.06 && progress < 0.94 ? index : -1;
      if (on !== lit) { rows.forEach((row, k) => row.classList.toggle('is-lit', k === on)); lit = on; }
    });
  });

  // scene-script:circle
  motionKit.scene('circle', () => {
    const section = document.getElementById('teams');
    const photo = section.querySelector('.tm-photo');
    [...section.querySelector('.tm-offer').children].forEach((child, index) => motionKit.set(child, { '--teams-i': index }));
    motionKit.measure(() => {
      let x = 0, y = 0;
      for (let node = photo; node && node !== section; node = node.offsetParent) { x += node.offsetLeft; y += node.offsetTop; }
      const w = photo.offsetWidth, h = photo.offsetHeight;
      motionKit.set(photo, {
        '--teams-x': `${innerWidth / 2 - (section.offsetLeft + x + w / 2)}px`,
        '--teams-y': `${innerHeight / 2 - (y + h / 2)}px`,
        '--teams-s': Math.max(innerWidth / w, innerHeight / h) * 1.02
      });
    });
  });
}
