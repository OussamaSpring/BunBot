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

  // 6. Interactive 34-Model Catalog Preview + PC Spec Model Finder
  const grid = document.getElementById("models-grid");
  const searchInput = document.getElementById("catalog-search");
  const filterButtons = document.querySelectorAll("[data-filter]");
  const countEl = document.getElementById("catalog-count");

  const ramSelect = document.getElementById("spec-ram");
  const cpuSelect = document.getElementById("spec-cpu");
  const gpuSelect = document.getElementById("spec-gpu");
  const goalButtons = document.querySelectorAll("[data-goal]");
  const finderBudget = document.getElementById("finder-budget");
  const finderResults = document.getElementById("finder-results");
  const finderGpuNote = document.getElementById("finder-gpu-note");
  const showCompatibleBtn = document.getElementById("finder-show-compatible");

  let allModels = [];
  let activeFilter = "all";
  let activeGoal = "general";
  let compatibleOnly = false;
  let lastCompatibleIds = new Set();

  function formatBytes(bytes) {
    if (!bytes || bytes <= 0) return "";
    const gb = bytes / (1024 * 1024 * 1024);
    return gb >= 1 ? `${gb.toFixed(1)} GB` : `${Math.round(bytes / (1024 * 1024))} MB`;
  }

  function parseTags(raw) {
    if (Array.isArray(raw)) return raw.map((t) => String(t).toLowerCase());
    if (typeof raw !== "string") return [];
    try {
      const parsed = JSON.parse(raw);
      return Array.isArray(parsed) ? parsed.map((t) => String(t).toLowerCase()) : [];
    } catch {
      return raw.toLowerCase().split(/[,\s]+/).filter(Boolean);
    }
  }

  function parseParamBillions(paramSize) {
    const s = String(paramSize || "").trim().toUpperCase();
    const match = s.match(/([\d.]+)\s*([MB])/);
    if (!match) return 1;
    const val = parseFloat(match[1]);
    return match[2] === "M" ? val / 1000 : val;
  }

  function parseRating(raw) {
    const s = String(raw || "").trim().toUpperCase();
    const match = s.match(/([\d.]+)\s*([KM]?)/);
    if (!match) return 0;
    const val = parseFloat(match[1]);
    if (match[2] === "M") return val * 1_000_000;
    if (match[2] === "K") return val * 1_000;
    return val;
  }

  function estimateModelRamGb(model) {
    const sizeGb = (model.sizeBytes || 0) / (1024 * 1024 * 1024);
    const paramB = parseParamBillions(model.parameterSize);
    const ctx = model.contextSize || 4096;
    const kvOverhead = Math.min(3.2, 0.35 + (ctx / 4096) * (0.4 + paramB * 0.03));
    return sizeGb + kvOverhead;
  }

  function computeUsableRamGb(totalRamGb) {
    const osReserve = Math.max(2.5, Math.min(8, totalRamGb * 0.28));
    return Math.max(1.2, totalRamGb - osReserve);
  }

  function detectHardwareHints() {
    if (cpuSelect && typeof navigator.hardwareConcurrency === "number") {
      const cores = navigator.hardwareConcurrency;
      cpuSelect.value = cores <= 4 ? "low" : cores <= 10 ? "mid" : "high";
    }
  }

  function scoreModel(model, usableRamGb, cpuTier, goal) {
    const estRam = estimateModelRamGb(model);
    const paramB = parseParamBillions(model.parameterSize);
    const tags = parseTags(model.tags);
    const popularity = Math.log10(Math.max(10, parseRating(model.rating)));

    const fit =
      estRam <= usableRamGb * 0.85
        ? "comfortable"
        : estRam <= usableRamGb * 1.05
          ? "tight"
          : "too-large";

    let score = 0;

    // Memory fit
    if (fit === "comfortable") score += 45;
    else if (fit === "tight") score += 12;
    else score -= 120;

    // Prefer stronger models that fit cleanly
    score += Math.log2(Math.max(0.15, paramB) + 1) * 14;

    // CPU speed comfort curve
    if (cpuTier === "low") {
      if (paramB <= 3.9) score += 20;
      else if (paramB <= 9) score -= 12;
      else score -= 40;
    } else if (cpuTier === "mid") {
      if (paramB <= 9.5) score += 16;
      else if (paramB <= 15) score += 4;
      else if (paramB <= 27) score -= 14;
      else score -= 30;
    } else {
      if (paramB <= 35) score += 14;
      else score += 6;
    }

    // Goal matching against catalog tags
    if (goal === "fast") {
      if (tags.includes("tiny") || tags.includes("fast")) score += 35;
      else if (tags.includes("lightweight")) score += 22;
      else if (paramB > 4) score -= 18;
    } else if (goal === "general") {
      if (tags.includes("general")) score += 16;
    } else if (tags.includes(goal)) {
      score += 36;
    } else {
      score -= 6;
    }

    // Popularity tie breaker
    score += popularity * 3.5;

    return { model, estRam, paramB, fit, score, tags };
  }

  function renderRecommendationCard(entry, label, isBest, cpuTier) {
    const { model, estRam, fit } = entry;
    const fitLabel =
      fit === "comfortable"
        ? "Comfortable fit"
        : fit === "tight"
          ? "Tight fit (may be slower)"
          : "Exceeds recommended RAM";
    const speedNote =
      cpuTier === "low" && entry.paramB >= 7
        ? "Slower on 2 to 4 cores"
        : cpuTier === "mid" && entry.paramB >= 20
          ? "Slower on 6 to 8 cores"
          : "Good expected speed";

    return `
      <article class="rec-card${isBest ? " is-best" : ""}">
        <div>
          <span class="rec-role caption-4">${label}</span>
          <div class="model-top" style="margin-top: 12px;">
            <h4 class="title-3">${model.name}</h4>
            <span class="model-badge caption-4">${model.parameterSize}</span>
          </div>
          <p class="body-6 model-meta" style="margin-top: 8px;">${model.description}</p>
        </div>
        <div class="caption-4 rec-fit">
          <div>${fitLabel} · ~${estRam.toFixed(1)} GB total RAM</div>
          <div>${formatBytes(model.sizeBytes)} download · ${speedNote}</div>
        </div>
      </article>`;
  }

  function renderModelFinder() {
    if (!finderResults || allModels.length === 0) return;

    const totalRamGb = Number(ramSelect?.value || 16);
    const cpuTier = cpuSelect?.value || "mid";
    const gpuVram = Number(gpuSelect?.value || 0);
    const usableRamGb = computeUsableRamGb(totalRamGb);

    if (finderBudget) {
      finderBudget.textContent = `~${usableRamGb.toFixed(1)} GB usable of ${totalRamGb} GB RAM`;
    }

    if (finderGpuNote) {
      finderGpuNote.textContent =
        gpuVram > 0
          ? `Your ${gpuVram} GB VRAM is noted for future GPU builds. Current BunBot releases run on CPU and system RAM only.`
          : "Current BunBot builds run on CPU and system RAM. GPU selection is saved for upcoming acceleration.";
    }

    const scored = allModels
      .map((m) => scoreModel(m, usableRamGb, cpuTier, activeGoal))
      .sort((a, b) => b.score - a.score);

    const fitting = scored.filter((s) => s.fit !== "too-large");
    lastCompatibleIds = new Set(fitting.map((s) => s.model.id));

    const pool = fitting.length > 0 ? fitting : scored.slice(-1);
    const best = pool[0];

    const fasterCandidates = fitting
      .filter((s) => s.model.id !== best.model.id && s.paramB < best.paramB)
      .sort((a, b) => {
        const goalA = activeGoal === "general" ? 0 : a.tags.includes(activeGoal) ? 1 : 0;
        const goalB = activeGoal === "general" ? 0 : b.tags.includes(activeGoal) ? 1 : 0;
        if (goalB !== goalA) return goalB - goalA;
        return b.score - a.score;
      });
    const faster =
      fasterCandidates[0] ||
      fitting.filter((s) => s.model.id !== best.model.id).sort((a, b) => a.estRam - b.estRam)[0] ||
      scored.find((s) => s.model.id !== best.model.id);

    const maxCandidates = fitting
      .filter((s) => s.model.id !== best.model.id && s.model.id !== faster?.model.id)
      .sort((a, b) => b.paramB - a.paramB || b.score - a.score);
    const maxQuality =
      maxCandidates[0] ||
      fitting.find((s) => s.model.id !== best.model.id && s.model.id !== faster?.model.id);

    const cards = [];
    if (best) cards.push(renderRecommendationCard(best, "Best overall", true, cpuTier));
    if (faster) cards.push(renderRecommendationCard(faster, "Faster pick", false, cpuTier));
    if (maxQuality) cards.push(renderRecommendationCard(maxQuality, "Max quality", false, cpuTier));

    finderResults.innerHTML = cards.join("");

    if (showCompatibleBtn) {
      showCompatibleBtn.textContent = compatibleOnly
        ? "Show all 34 models"
        : `Show ${fitting.length} compatible models`;
    }

    if (compatibleOnly) {
      renderCatalog();
    }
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
      const matchesSpec = !compatibleOnly || lastCompatibleIds.has(m.id);
      return matchesText && matchesTag && matchesSpec;
    });

    if (countEl) {
      const totalSuffix = compatibleOnly ? " matching your PC specs" : "";
      countEl.textContent = `${filtered.length} models shown${totalSuffix}`;
    }

    if (filtered.length === 0) {
      grid.innerHTML = `<div class="catalog-state body-6" style="grid-column: 1 / -1;">No matching models found. Try clearing your search filter or showing all models.</div>`;
      return;
    }

    grid.innerHTML = filtered
      .slice(0, compatibleOnly ? 34 : 12)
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
      detectHardwareHints();
      renderModelFinder();
      renderCatalog();
    } catch {
      if (finderBudget) finderBudget.textContent = "Unavailable";
      if (finderResults) {
        finderResults.innerHTML = `<div class="catalog-state body-6" style="grid-column: 1 / -1;">Unable to load catalog data right now. Refresh the page to try again.</div>`;
      }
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

  ramSelect?.addEventListener("change", renderModelFinder);
  cpuSelect?.addEventListener("change", renderModelFinder);
  gpuSelect?.addEventListener("change", renderModelFinder);
  goalButtons.forEach((btn) => {
    btn.addEventListener("click", () => {
      goalButtons.forEach((b) => b.classList.remove("is-active"));
      btn.classList.add("is-active");
      activeGoal = btn.getAttribute("data-goal") || "general";
      renderModelFinder();
    });
  });

  showCompatibleBtn?.addEventListener("click", () => {
    compatibleOnly = !compatibleOnly;
    showCompatibleBtn.textContent = compatibleOnly
      ? "Show all 34 models"
      : `Show ${lastCompatibleIds.size} compatible models`;
    renderCatalog();
    if (compatibleOnly) {
      countEl?.scrollIntoView({ behavior: "smooth", block: "center" });
    }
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
