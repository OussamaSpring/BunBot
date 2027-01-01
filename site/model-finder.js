(() => {
  const REPO = "OussamaSpring/BunBot";
  const FALLBACK_URL = `https://github.com/${REPO}/releases/latest`;
  const root = document.documentElement;

  // 1. Theme toggle (shared storage key with landing page)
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
    link.style.transitionDelay = `${Math.min(idx * 60, 400)}ms`;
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
      { threshold: 0.1 }
    );
    reveals.forEach((el) => revealObs.observe(el));
  } else {
    reveals.forEach((el) => el.classList.add("is-shown"));
  }

  // 4. Latest GitHub Release download links
  const downloadBtns = document.querySelectorAll("[data-download-cta]");
  async function resolveLatestRelease() {
    try {
      const res = await fetch(`https://api.github.com/repos/${REPO}/releases?per_page=1`, {
        headers: { Accept: "application/vnd.github+json" }
      });
      if (!res.ok) throw new Error("Release lookup unavailable");
      const releases = await res.json();
      const latest = Array.isArray(releases) ? releases[0] : null;
      const setupAsset = (latest?.assets || []).find(
        (a) => typeof a.name === "string" && a.name.toLowerCase().endsWith(".exe")
      );
      if (setupAsset?.browser_download_url) {
        downloadBtns.forEach((btn) => btn.setAttribute("href", setupAsset.browser_download_url));
      }
    } catch {
      downloadBtns.forEach((btn) => btn.setAttribute("href", FALLBACK_URL));
    }
  }
  resolveLatestRelease();

  // 5. RAM & CPU Model Finder
  const ramSelect = document.getElementById("spec-ram");
  const cpuSelect = document.getElementById("spec-cpu");
  const goalButtons = document.querySelectorAll("[data-goal]");
  const finderBudget = document.getElementById("finder-budget");
  const finderResults = document.getElementById("finder-results");
  const compatibleGrid = document.getElementById("compatible-grid");
  const compatibleCount = document.getElementById("compatible-count");
  const compatibleSearch = document.getElementById("compatible-search");

  let allModels = [];
  let activeGoal = "general";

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

  function detectCpuHint() {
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
          : "tooLarge";

    let score = 0;

    if (fit === "comfortable") score += 45;
    else if (fit === "tight") score += 12;
    else score -= 120;

    score += Math.log2(Math.max(0.15, paramB) + 1) * 14;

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

    score += popularity * 3.5;

    return { model, estRam, paramB, fit, score, tags };
  }

  function speedNoteFor(paramB, cpuTier) {
    if (cpuTier === "low" && paramB >= 7) return "Slower on 2 to 4 cores";
    if (cpuTier === "mid" && paramB >= 20) return "Slower on 6 to 8 cores";
    return "Good expected speed";
  }

  function renderRecommendationCard(entry, label, isBest, cpuTier) {
    const { model, estRam, fit, paramB } = entry;
    const fitLabel =
      fit === "comfortable"
        ? "Comfortable fit"
        : fit === "tight"
          ? "Tight fit (may be slower)"
          : "Exceeds recommended RAM";

    return `
      <article class="rec-card${isBest ? " is-best" : ""}">
        <div>
          <span class="rec-role caption-4">${label}</span>
          <div class="model-top" style="margin-top: 12px;">
            <h3 class="title-3">${model.name}</h3>
            <span class="model-badge caption-4">${model.parameterSize}</span>
          </div>
          <p class="body-6 model-meta" style="margin-top: 8px;">${model.description}</p>
        </div>
        <div class="caption-4 rec-fit">
          <span>${fitLabel} · ~${estRam.toFixed(1)} GB total RAM</span>
          <span>${formatBytes(model.sizeBytes)} download · ${speedNoteFor(paramB, cpuTier)}</span>
        </div>
      </article>`;
  }

  function render() {
    if (allModels.length === 0) return;

    const totalRamGb = Number(ramSelect?.value || 16);
    const cpuTier = cpuSelect?.value || "mid";
    const usableRamGb = computeUsableRamGb(totalRamGb);

    if (finderBudget) {
      finderBudget.textContent = `~${usableRamGb.toFixed(1)} GB usable of ${totalRamGb} GB RAM`;
    }

    const scored = allModels
      .map((m) => scoreModel(m, usableRamGb, cpuTier, activeGoal))
      .sort((a, b) => b.score - a.score);

    const fitting = scored.filter((s) => s.fit !== "tooLarge");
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

    if (finderResults) {
      const cards = [];
      if (best) cards.push(renderRecommendationCard(best, "Best overall", true, cpuTier));
      if (faster) cards.push(renderRecommendationCard(faster, "Faster pick", false, cpuTier));
      if (maxQuality) cards.push(renderRecommendationCard(maxQuality, "Max quality", false, cpuTier));
      finderResults.innerHTML = cards.join("");
    }

    if (compatibleGrid) {
      const query = (compatibleSearch?.value || "").trim().toLowerCase();
      const filtered = fitting.filter((entry) => {
        if (!query) return true;
        const m = entry.model;
        return (
          m.name.toLowerCase().includes(query) ||
          m.description.toLowerCase().includes(query) ||
          m.parameterSize.toLowerCase().includes(query)
        );
      });

      if (compatibleCount) {
        compatibleCount.textContent = `${filtered.length} of ${fitting.length} compatible models shown`;
      }

      if (filtered.length === 0) {
        compatibleGrid.innerHTML = `<div class="catalog-state body-6" style="grid-column: 1 / -1;">No compatible models match your search. Clear the search box to see every model that fits your PC.</div>`;
        return;
      }

      compatibleGrid.innerHTML = filtered
        .map(
          (entry) => `
          <article class="model-card">
            <div>
              <div class="model-top">
                <h3 class="title-3">${entry.model.name}</h3>
                <span class="model-badge caption-4">${entry.model.parameterSize}</span>
              </div>
              <p class="body-6 model-meta" style="margin-top: 8px;">${entry.model.description}</p>
            </div>
            <div class="model-card-footer caption-4">
              <span class="model-meta">${formatBytes(entry.model.sizeBytes)} · ~${entry.estRam.toFixed(1)} GB RAM</span>
              <span class="fit-pill${entry.fit === "comfortable" ? " is-comfortable" : ""}">
                ${entry.fit === "comfortable" ? "Comfortable" : "Tight fit"}
              </span>
            </div>
          </article>`
        )
        .join("");
    }
  }

  async function loadCatalog() {
    try {
      const res = await fetch("./catalog.json");
      if (!res.ok) throw new Error("Failed to load catalog");
      const data = await res.json();
      allModels = Array.isArray(data.models) ? data.models : [];
      detectCpuHint();
      render();
    } catch {
      if (finderBudget) finderBudget.textContent = "Unavailable";
      const errHtml = `<div class="catalog-state body-6" style="grid-column: 1 / -1;">Unable to load catalog data right now. Refresh the page to try again.</div>`;
      if (finderResults) finderResults.innerHTML = errHtml;
      if (compatibleGrid) compatibleGrid.innerHTML = errHtml;
      if (compatibleCount) compatibleCount.textContent = "Catalog unavailable";
    }
  }

  ramSelect?.addEventListener("change", render);
  cpuSelect?.addEventListener("change", render);
  compatibleSearch?.addEventListener("input", render);
  goalButtons.forEach((btn) => {
    btn.addEventListener("click", () => {
      goalButtons.forEach((b) => b.classList.remove("is-active"));
      btn.classList.add("is-active");
      activeGoal = btn.getAttribute("data-goal") || "general";
      render();
    });
  });

  loadCatalog();
})();
