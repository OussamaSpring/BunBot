(() => {
  const REPO = "OussamaSpring/BunBot";
  const FALLBACK_URL = `https://github.com/${REPO}/releases/latest`;
  const root = document.documentElement;

  // 1. Theme toggle
  const savedTheme = localStorage.getItem("bunbot-theme") || "light";
  root.setAttribute("data-theme", savedTheme);

  const themeBtn = document.getElementById("theme-toggle");
  const sunIcon = document.getElementById("icon-sun");
  const moonIcon = document.getElementById("icon-moon");

  function syncThemeIcons() {
    const isDark = root.getAttribute("data-theme") === "dark";
    if (sunIcon && moonIcon) {
      sunIcon.style.display = isDark ? "block" : "none";
      moonIcon.style.display = isDark ? "none" : "block";
    }
  }
  syncThemeIcons();

  themeBtn?.addEventListener("click", () => {
    const next = root.getAttribute("data-theme") === "dark" ? "light" : "dark";
    root.setAttribute("data-theme", next);
    localStorage.setItem("bunbot-theme", next);
    syncThemeIcons();
  });

  // 2. Mobile drawer navigation with staggered link entrance
  const menuBtn = document.getElementById("menu-toggle");
  const drawer = document.getElementById("mobile-drawer");
  const drawerLinks = drawer ? Array.from(drawer.querySelectorAll(".drawer-link")) : [];

  drawerLinks.forEach((link, idx) => {
    const delay = Math.min(idx * 60, 400);
    link.style.transitionDelay = `${delay}ms`;
  });

  function setDrawerOpen(open) {
    if (!menuBtn || !drawer) return;
    menuBtn.setAttribute("aria-expanded", String(open));
    drawer.classList.toggle("is-open", open);
    drawer.setAttribute("aria-hidden", String(!open));
  }

  menuBtn?.addEventListener("click", () => {
    const isOpen = menuBtn.getAttribute("aria-expanded") === "true";
    setDrawerOpen(!isOpen);
  });

  drawerLinks.forEach((link) => {
    link.addEventListener("click", () => setDrawerOpen(false));
  });

  // 3. Scroll reveal once (IntersectionObserver)
  const reveals = document.querySelectorAll(".reveal");
  if ("IntersectionObserver" in window) {
    const revealObs = new IntersectionObserver(
      (entries) => {
        entries.forEach((entry) => {
          if (entry.isIntersecting) {
            entry.target.classList.add("is-shown");
            revealObs.unobserve(entry.target);
          }
        });
      },
      { threshold: 0.14 }
    );
    reveals.forEach((el) => revealObs.observe(el));
  } else {
    reveals.forEach((el) => el.classList.add("is-shown"));
  }

  // 4. Word-by-word tagline reveal (B11)
  const taglineEl = document.getElementById("tagline-reveal");
  if (taglineEl) {
    const words = taglineEl.textContent.trim().split(/\s+/);
    taglineEl.textContent = "";
    const spans = words.map((word) => {
      const span = document.createElement("span");
      span.className = "reveal-word";
      span.textContent = word;
      taglineEl.appendChild(span);
      taglineEl.appendChild(document.createTextNode(" "));
      return span;
    });

    if (window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
      spans.forEach((s) => s.classList.add("is-visible"));
    } else {
      let ticking = false;
      const updateWordReveal = () => {
        ticking = false;
        const triggerY = window.innerHeight * 0.72;
        spans.forEach((span) => {
          const rect = span.getBoundingClientRect();
          if (rect.top <= triggerY) {
            span.classList.add("is-visible");
          }
        });
      };

      const onScroll = () => {
        if (!ticking) {
          ticking = true;
          requestAnimationFrame(updateWordReveal);
        }
      };

      window.addEventListener("scroll", onScroll, { passive: true });
      updateWordReveal();
    }
  }

  // 5. Latest GitHub Release wiring for Download buttons
  const downloadBtns = document.querySelectorAll("[data-download-cta]");
  const versionBadge = document.getElementById("release-badge");

  async function resolveLatestRelease() {
    try {
      const res = await fetch(`https://api.github.com/repos/${REPO}/releases?per_page=1`, {
        headers: { Accept: "application/vnd.github+json" }
      });
      if (!res.ok) throw new Error("Release lookup unavailable");
      const releases = await res.json();
      const latest = Array.isArray(releases) ? releases[0] : null;
      if (!latest) return;

      if (versionBadge && latest.tag_name) {
        versionBadge.textContent = `${latest.tag_name} · Windows 10 and 11 · GPLv3`;
      }

      const setupAsset = (latest.assets || []).find(
        (a) => typeof a.name === "string" && a.name.toLowerCase().endsWith(".exe")
      );
      if (setupAsset?.browser_download_url) {
        downloadBtns.forEach((btn) => {
          btn.setAttribute("href", setupAsset.browser_download_url);
        });
      }
    } catch {
      downloadBtns.forEach((btn) => btn.setAttribute("href", FALLBACK_URL));
    }
  }
  resolveLatestRelease();

  // 6. Interactive 34-Model Catalog Preview
  const grid = document.getElementById("models-grid");
  const searchInput = document.getElementById("catalog-search");
  const filterButtons = document.querySelectorAll("[data-filter]");
  const countEl = document.getElementById("catalog-count");
  let allModels = [];
  let activeFilter = "all";

  function formatBytes(bytes) {
    if (!bytes || bytes <= 0) return "";
    const gb = bytes / (1024 * 1024 * 1024);
    return gb >= 1 ? `${gb.toFixed(1)} GB` : `${Math.round(bytes / (1024 * 1024))} MB`;
  }

  function renderCatalog() {
    if (!grid) return;
    const query = (searchInput?.value || "").trim().toLowerCase();

    const filtered = allModels.filter((m) => {
      const matchesText =
        !query ||
        m.name.toLowerCase().includes(query) ||
        m.description.toLowerCase().includes(query) ||
        m.parameterSize.toLowerCase().includes(query);
      const tags = (m.tags || "").toLowerCase();
      const matchesTag = activeFilter === "all" || tags.includes(activeFilter);
      return matchesText && matchesTag;
    });

    if (countEl) {
      countEl.textContent = `${filtered.length} models shown`;
    }

    if (filtered.length === 0) {
      grid.innerHTML = `<div class="catalog-state body-6" style="grid-column: 1 / -1;">No matching models found. Try clearing your search filter.</div>`;
      return;
    }

    grid.innerHTML = filtered
      .slice(0, 12)
      .map(
        (m) => `
        <article class="model-card">
          <div>
            <div class="model-top">
              <h3 class="title-3">${m.name}</h3>
              <span class="model-badge caption-4">${m.parameterSize}</span>
            </div>
            <p class="body-6 model-meta" style="margin-top: 8px;">${m.description}</p>
          </div>
          <p class="caption-4 model-meta">${formatBytes(m.sizeBytes)} · ★ ${m.rating}</p>
        </article>`
      )
      .join("");
  }

  async function loadCatalog() {
    if (!grid) return;
    grid.innerHTML = `
      <div class="skeleton-card" aria-hidden="true"></div>
      <div class="skeleton-card" aria-hidden="true"></div>
      <div class="skeleton-card" aria-hidden="true"></div>`;

    try {
      const res = await fetch("./catalog.json");
      if (!res.ok) throw new Error("Failed to load catalog");
      const data = await res.json();
      allModels = Array.isArray(data.models) ? data.models : [];
      renderCatalog();
    } catch {
      grid.innerHTML = `<div class="catalog-state body-6" style="grid-column: 1 / -1;">Unable to load catalog preview right now. Open BunBot to browse all 34 GGUF models locally.</div>`;
    }
  }

  searchInput?.addEventListener("input", renderCatalog);
  filterButtons.forEach((btn) => {
    btn.addEventListener("click", () => {
      filterButtons.forEach((b) => b.classList.remove("is-active"));
      btn.classList.add("is-active");
      activeFilter = btn.getAttribute("data-filter") || "all";
      renderCatalog();
    });
  });

  loadCatalog();

  // 7. FAQ Accordion
  document.querySelectorAll(".faq-trigger").forEach((trigger) => {
    trigger.addEventListener("click", () => {
      const expanded = trigger.getAttribute("aria-expanded") === "true";
      const answer = trigger.nextElementSibling;
      trigger.setAttribute("aria-expanded", String(!expanded));
      if (answer) answer.hidden = expanded;
    });
  });
})();
