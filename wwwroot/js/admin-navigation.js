(() => {
    const navigation = document.querySelector('.admin-nav');
    if (!navigation) return;

    const links = [...navigation.querySelectorAll('a[href]')];

    function setActive(link) {
        links.forEach(item => {
            const active = item === link;
            item.classList.toggle('active', active);
            if (active) item.setAttribute('aria-current', 'page');
            else item.removeAttribute('aria-current');
        });
    }

    function selectFromLocation() {
        const path = window.location.pathname;
        const hash = window.location.hash;
        const match = links.find(link => {
            const target = new URL(link.href, window.location.origin);
            return target.pathname === path && target.hash === hash && hash;
        }) || links.find(link => {
            const target = new URL(link.href, window.location.origin);
            return target.pathname === path && !target.hash;
        });
        if (match) setActive(match);
    }

    links.forEach(link => {
        link.addEventListener('click', () => {
            const target = new URL(link.href, window.location.origin);
            if (target.pathname === window.location.pathname && target.hash) setActive(link);
        });
    });

    window.addEventListener('hashchange', selectFromLocation);
    selectFromLocation();

    if ('IntersectionObserver' in window) {
        const sections = links.map(link => {
            const target = new URL(link.href, window.location.origin);
            if (target.pathname !== window.location.pathname || !target.hash) return null;
            const section = document.getElementById(decodeURIComponent(target.hash.slice(1)));
            return section ? { link, section } : null;
        }).filter(Boolean);

        const visibleSections = new Map();
        const observer = new IntersectionObserver(entries => {
            entries.forEach(entry => visibleSections.set(entry.target, entry.isIntersecting));
            const current = sections.find(item => visibleSections.get(item.section));
            if (current) setActive(current.link);
        }, { rootMargin: '-15% 0px -70% 0px' });

        sections.forEach(item => observer.observe(item.section));
    }
})();
