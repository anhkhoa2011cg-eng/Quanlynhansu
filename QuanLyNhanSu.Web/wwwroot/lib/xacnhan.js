// Hỏi lại trước thao tác khó hoàn tác
document.addEventListener('submit', e => {
  const hoi = e.target.dataset.hoi;
  if (hoi && !confirm(hoi)) e.preventDefault();
});
