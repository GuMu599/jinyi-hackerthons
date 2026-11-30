const pages = window.wanchengPages;
const byId = (id) => document.getElementById(id);
const stage = byId("stage");
const layers = byId("layers");
let page = pages[0];
let activeLayer = "original";
const fileMode = location.protocol === "file:";

function prepareFileLink(link) {
  if (!fileMode) return;
  link.removeAttribute("download");
  link.target = "_blank";
  link.rel = "noopener";
}
const layerSpecs = [
  { id: "original", label: "原图", file: "original.jpg", note: "原始效果图 · 2560 × 1440" },
  { id: "background", label: "纯背景", file: "background.jpg", note: "遮挡区为 AI 局部补绘 · 2560 × 1440" },
  { id: "ui", label: "透明 UI", file: "ui.png", note: "整页透明 UI · 2560 × 1440" },
  { id: "frosted", label: "圆角磨砂", file: "dialogue-frosted.jpg", note: "左右独立圆角 · 实时背景模糊" },
  { id: "frosted-ui", label: "磨砂 UI 层", file: "ui-frosted.png", note: "对话新版透明 UI · 2560 × 1440" },
];

function make(tag, className, label) {
  const node = document.createElement(tag);
  if (className) node.className = className;
  if (label) node.textContent = label;
  return node;
}

function image(src, alt, lazy = false) {
  const node = new Image();
  node.src = src;
  node.alt = alt;
  if (lazy) node.loading = "lazy";
  return node;
}

function displayLayer() {
  const layer = layerSpecs.find((item) => item.id === activeLayer);
  const frosted = activeLayer === "frosted";
  stage.classList.toggle("glass-stage", frosted);
  stage.replaceChildren();
  for (const tab of layers.children) {
    tab.setAttribute("aria-pressed", String(tab.dataset.layer === activeLayer));
  }
  if (frosted && CSS.supports("backdrop-filter", "blur(2px)")) {
    stage.append(
      image(page.path + "/background.jpg", "吴成对话场景"),
      image(page.path + "/dialogue-static.png", ""),
    );
    const dialogue = make("div", "wancheng-glass-dialogue");
    dialogue.append(make("span", "wancheng-glass-speaker", "吴成"), make("span", "wancheng-glass-line", "能动就应一声！"));
    stage.append(dialogue);
  } else {
    stage.append(image(page.path + "/" + layer.file, page.label + " · " + layer.label));
  }
  byId("layer-info").textContent = layer.note;
  byId("layer-download").href = page.path + "/" + layer.file;
  byId("layer-download").download = page.id + "-" + layer.file;
  prepareFileLink(byId("layer-download"));
}

function showAsset(asset) {
  const dialog = byId("asset-dialog");
  const picture = byId("detail-image");
  byId("detail-title").textContent = asset.label;
  picture.src = asset.src;
  picture.alt = asset.label;
  picture.parentElement.classList.toggle("light-checker", asset.kind === "ink");
  const width = asset.rect[2] - asset.rect[0];
  const height = asset.rect[3] - asset.rect[1];
  byId("detail-meta").textContent = [width + " × " + height + " PNG", asset.text].filter(Boolean).join(" · ");
  byId("detail-download").href = asset.src;
  byId("detail-download").download = page.id + "-" + asset.id + ".png";
  prepareFileLink(byId("detail-download"));
  dialog.showModal();
}

function renderAssets() {
  const query = byId("asset-search").value.trim().toLowerCase();
  const results = page.elements.filter((asset) => [asset.id, asset.label, asset.text].join(" ").toLowerCase().includes(query));
  byId("assets").replaceChildren();
  byId("asset-count").textContent = results.length + " / " + page.elements.length + " 个 PNG";
  byId("empty").hidden = results.length > 0;
  for (const asset of results) {
    const card = make("article", "asset");
    const thumb = make("button", "asset-thumb checker");
    thumb.type = "button";
    thumb.classList.toggle("light-checker", asset.kind === "ink");
    thumb.setAttribute("aria-label", "查看" + asset.label);
    thumb.append(image(asset.src, "", true));
    thumb.addEventListener("click", () => showAsset(asset));
    const details = make("div", "asset-action");
    const download = make("a", "", fileMode ? "PNG ↗" : "PNG ↓");
    download.href = asset.src;
    download.download = page.id + "-" + asset.id + ".png";
    prepareFileLink(download);
    download.setAttribute("aria-label", (fileMode ? "打开" : "下载") + asset.label);
    details.append(make("span", "", asset.label), download);
    card.append(thumb, details);
    byId("assets").append(card);
  }
}

function selectPage(nextPage) {
  page = nextPage;
  byId("page-title").textContent = page.label;
  byId("asset-search").value = "";
  activeLayer = "original";
  for (const button of byId("page-nav").children) {
    button.setAttribute("aria-current", String(button.dataset.page === page.id));
  }
  layers.replaceChildren();
  for (const layer of layerSpecs) {
    if (layer.id.startsWith("frosted") && page.id !== "02-wucheng-interaction") continue;
    const tab = make("button", "", layer.label);
    tab.type = "button";
    tab.dataset.layer = layer.id;
    tab.addEventListener("click", () => {
      activeLayer = layer.id;
      displayLayer();
    });
    layers.append(tab);
  }
  displayLayer();
  renderAssets();
}

if (fileMode) {
  byId("layer-download").textContent = "打开当前图层 ↗";
  byId("detail-download").textContent = "打开 PNG ↗";
}

byId("summary").textContent = pages.length + " 张效果图 · " + pages.reduce((total, item) => total + item.elements.length, 0) + " 个独立组件";
for (const item of pages) {
  const button = make("button", "page-choice");
  button.type = "button";
  button.dataset.page = item.id;
  button.append(image(item.path + "/thumbnail.jpg", ""), make("span", "", item.label));
  button.addEventListener("click", () => selectPage(item));
  byId("page-nav").append(button);
}
byId("asset-search").addEventListener("input", renderAssets);
selectPage(pages[0]);
