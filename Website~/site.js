const reduced = matchMedia("(prefers-reduced-motion: reduce)");
const ICON = {
  pause: '<svg viewBox="0 0 8 8" shape-rendering="crispEdges" aria-hidden="true"><path d="M1 0h2v8H1zM5 0h2v8H5z"/></svg>',
  play: '<svg viewBox="0 0 8 8" shape-rendering="crispEdges" aria-hidden="true"><path d="M1 0h2v1h2v1h1v1h1v2H6v1H5v1H3v1H1z"/></svg>',
};

function setButton(button, playing, name) {
  button.innerHTML = playing ? ICON.pause : ICON.play;
  button.setAttribute("aria-label", `${playing ? "Pause" : "Play"} ${name}`);
  button.toggleAttribute("data-paused", !playing);
}

// Plays a video while it is on screen, unless the visitor paused it or prefers less motion.
function autoplay(video, button, name) {
  let wanted = !reduced.matches;
  let visible = false;
  const apply = () => {
    if (wanted && visible) {
      video.play().catch((error) => {
        if (error.name !== "NotAllowedError") return;
        wanted = false;
        setButton(button, false, name);
      });
    }
    else video.pause();
    setButton(button, wanted, name);
  };
  button.addEventListener("click", () => { wanted = !wanted; apply(); });
  new IntersectionObserver(([entry]) => { visible = entry.isIntersecting; apply(); }, { threshold: 0.1 }).observe(video);
  apply();
}

for (const clip of document.querySelectorAll(".clip")) {
  const video = clip.querySelector("video");
  if (video) autoplay(video, clip.querySelector("button"), clip.dataset.name);
}

// 3D against pixels: the pixel side is cut along a staircase that follows the pointer.
const compare = document.querySelector(".compare");
if (compare) {
  const range = compare.querySelector("input");
  const pixels = compare.querySelector(".px");
  const line = compare.querySelector(".line");
  const grip = compare.querySelector(".grip");
  let touched = false;
  const cut = () => {
    const { width, height } = compare.getBoundingClientRect();
    const step = height / 15;
    const centre = range.value / 100 * width;
    const shape = (offset) => {
      const points = [];
      for (let row = 0; row < 15; row++) {
        const x = centre + offset + Math.round((7 - row) * 0.6) * step;
        points.push(`${x}px ${row * step + offset}px`, `${x}px ${(row + 1) * step + offset}px`);
      }
      return `polygon(${points.join()}, ${width * 2}px ${height + offset}px, ${width * 2}px ${offset}px)`;
    };
    pixels.style.clipPath = shape(0);
    line.style.clipPath = shape(-4);
    grip.style.left = `${Math.min(Math.max(centre, 32), width - 32)}px`;
  };
  const follow = (event) => {
    const box = compare.getBoundingClientRect();
    range.value = (event.clientX - box.left) / box.width * 100;
    cut();
  };
  compare.addEventListener("pointerdown", (event) => { touched = true; compare.setPointerCapture(event.pointerId); follow(event); });
  compare.addEventListener("pointermove", (event) => { if (compare.hasPointerCapture(event.pointerId)) follow(event); });
  range.addEventListener("input", () => { touched = true; cut(); });
  new ResizeObserver(cut).observe(compare);

  // Pulled across once on first sight, to show that it moves.
  new IntersectionObserver(([entry], observer) => {
    if (!entry.isIntersecting) return;
    observer.disconnect();
    if (reduced.matches || touched) return;
    const start = performance.now();
    const sweep = (now) => {
      if (touched) return;
      const t = Math.min((now - start) / 1400, 1);
      range.value = 92 - 42 * (1 - (1 - t) ** 3);
      cut();
      if (t < 1) requestAnimationFrame(sweep);
    };
    requestAnimationFrame(sweep);
  }, { threshold: 0.5 }).observe(compare);
}

for (const group of document.querySelectorAll(".picker")) {
  const image = document.getElementById(group.dataset.for);
  const buttons = [...group.querySelectorAll("button")];
  for (const button of buttons) {
    button.addEventListener("pointerenter", () => { new Image().src = button.dataset.src; }, { once: true });
    button.addEventListener("click", () => {
      image.src = button.dataset.src;
      image.alt = button.dataset.alt ?? image.alt;
      for (const other of buttons) other.setAttribute("aria-pressed", String(other === button));
    });
  }
}

for (const block of document.querySelectorAll(".code")) {
  const button = document.createElement("button");
  button.type = "button";
  button.textContent = "Copy";
  button.addEventListener("click", async () => {
    const code = block.querySelector("code");
    try {
      await navigator.clipboard.writeText(code.textContent);
      button.textContent = "Copied";
    } catch {
      getSelection().selectAllChildren(code);
      button.textContent = "Press Ctrl+C";
    }
    setTimeout(() => { button.textContent = "Copy"; }, 1600);
  });
  block.append(button);
}

// Marks the section being read in the page's contents list.
const entries = new Map([...document.querySelectorAll(".toc a")].map((link) => [link.hash.slice(1), link]));
if (entries.size) {
  const headings = [...entries.keys()].map((id) => document.getElementById(id));
  const mark = () => {
    const current = headings.findLast((heading) => heading.getBoundingClientRect().top < 160) ?? headings[0];
    for (const [id, link] of entries) {
      if (id === current.id) link.setAttribute("aria-current", "true");
      else link.removeAttribute("aria-current");
    }
  };
  addEventListener("scroll", mark, { passive: true });
  mark();
}
