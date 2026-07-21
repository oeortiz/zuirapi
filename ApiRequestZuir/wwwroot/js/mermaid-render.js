mermaid.initialize({ startOnLoad: false, theme: "default" });

window.renderMermaidDiagrams = function () {
    mermaid.run({ querySelector: ".mermaid" });
};
