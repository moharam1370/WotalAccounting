window.wotalPrintSale = async function (sheet, size) {
    const frame = document.createElement("iframe");
    frame.style.cssText = "position:fixed;width:0;height:0;border:0";
    document.body.append(frame);
    const target = frame.contentDocument;
    target.documentElement.lang = "fa";
    target.documentElement.dir = "rtl";
    const link = target.createElement("link");
    link.rel = "stylesheet";
    link.href = new URL("sale-print.css", document.baseURI).href;
    const ready = new Promise((resolve,reject) => { link.onload = resolve; link.onerror = reject; });
    target.head.append(link);
    const rule = target.createElement("style");
    rule.textContent = "@page {size:" + (size === "A5" ? "A5" : "A4") + ";margin:10mm}";
    target.head.append(rule);
    target.body.append(target.importNode(sheet,true));
    try {
        await ready;
        frame.contentWindow.onafterprint = () => frame.remove();
        frame.contentWindow.print();
    } catch (error) { frame.remove(); throw error; }
};
