window.downloadStream = async (name, ref, mime) => {
  const buf = await ref.arrayBuffer();
  const url = URL.createObjectURL(new Blob([buf], { type: mime }));
  const a = document.createElement('a'); a.href = url; a.download = name; a.click();
  setTimeout(() => URL.revokeObjectURL(url), 5000);
};
window.themeStore = {
  get: () => localStorage.getItem('app-theme'),
  set: v => localStorage.setItem('app-theme', v)
};
