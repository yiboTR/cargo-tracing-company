function toggleSidebar() {
    const sidebar = document.getElementById('sidebar');
    if (sidebar) sidebar.classList.toggle('open');
}
setTimeout(() => {
    document.querySelectorAll('.toast').forEach(t => {
        setTimeout(() => t.style.display = 'none', 5000);
    });
}, 100);
