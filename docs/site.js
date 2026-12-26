(() => {
  const labels = {
    1:"One drive · one row",
    2:"Two drives · one compact column",
    3:"Three drives · two columns",
    4:"Four drives · a two-by-two stack"
  };
  const picture = document.getElementById("meter-image");
  const caption = document.getElementById("meter-description");
  const buttons = Array.from(document.querySelectorAll("[data-layout]"));
  function select(button) {
    const n = Number(button.dataset.layout);
    if (!labels[n]) return;
    buttons.forEach(b => b.setAttribute("aria-pressed", String(b === button)));
    picture.src = "images/meter-" + n + ".png";
    picture.alt = "Illustrative " + labels[n].toLowerCase() + " taskbar layout";
    caption.textContent = labels[n];
  }
  buttons.forEach(button => button.addEventListener("click", () => select(button)));
})();