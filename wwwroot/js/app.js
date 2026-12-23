async function api(method, url, body) {
  const options = { method, headers: {} };
  if (body !== undefined) {
    options.headers["Content-Type"] = "application/json";
    options.body = JSON.stringify(body);
  }
  const res = await fetch(url, options);
  if (res.status === 401 && !url.startsWith("/auth/")) {
    window.location = "/login.html";
    return null;
  }
  const text = await res.text();
  const data = text ? JSON.parse(text) : {};
  if (!res.ok) {
    throw new Error(data.error || "Request failed");
  }
  return data;
}

function showMessage(el, text, ok) {
  el.textContent = text;
  el.className = "msg " + (ok ? "ok" : "error");
}

function badge(value) {
  return `<span class="badge ${value}">${value.replace("_", " ")}</span>`;
}

function escapeHtml(value) {
  return String(value ?? "").replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
}

async function loadShell(active) {
  const me = await api("GET", "/api/me");
  if (!me) return null;
  const links = [["dashboard", "Dashboard"], ["bookings", "My bookings"], ["profile", "Profile"]];
  if (me.role === "agent" || me.role === "admin") links.push(["counter", "Counter"]);
  if (me.role === "admin") links.push(["partners", "Partners"]);
  document.querySelector("header nav").innerHTML = links
    .map(([page, label]) => `<a href="/${page}.html" class="${page === active ? "active" : ""}">${label}</a>`)
    .join("") + `<span class="who">${escapeHtml(me.fullName)} &middot; ${me.role}</span><button class="secondary small" id="logout">Sign out</button>`;
  document.getElementById("logout").addEventListener("click", async () => {
    await api("POST", "/auth/logout");
    window.location = "/login.html";
  });
  return me;
}
