// Everything here is an extra: without it the pages still show, with times in Central.
(() => {
    const minute = 60_000;
    let lastTry = Date.now();
    let quickTries = 0;
    let timer;

    const pool = () => document.querySelector("[data-pool]")?.dataset.pool;
    const isStale = () =>
        Date.now() - Date.parse(document.querySelector("[data-rendered]").dataset.rendered) > minute;

    // Private browsing can refuse storage; then nobody is highlighted.
    const readMe = () => {
        try {
            return localStorage.getItem(`me:${pool()}`);
        } catch {
            return null;
        }
    };
    const writeMe = (slug) => {
        try {
            if (slug) localStorage.setItem(`me:${pool()}`, slug);
            else localStorage.removeItem(`me:${pool()}`);
        } catch {
            // Nothing to do: the highlight just won't last.
        }
    };

    function showTimes() {
        const format = new Intl.DateTimeFormat(undefined, {
            weekday: "short",
            month: "short",
            day: "numeric",
            hour: "numeric",
            minute: "2-digit",
        });
        for (const time of document.querySelectorAll("time[datetime]"))
            time.textContent = format.format(new Date(time.dateTime));
    }

    // On the closed card: "You + 14" beside the team you picked, or a line when it isn't playing.
    function showMyPick(game) {
        const mine = game.querySelector(".pickers li.me")?.closest("section");
        let isPlaying = false;
        for (const count of game.querySelectorAll(".count")) {
            const team = count.closest("[data-side]").dataset.side;
            const pickers = game.querySelectorAll(`.pickers [data-team="${team}"] li`).length;
            const isMine = mine?.dataset.team === team;
            isPlaying ||= isMine;
            count.classList.toggle("mine", isMine);
            if (!isMine) count.textContent = `${pickers} picked`;
            else count.textContent = pickers > 1 ? `You + ${pickers - 1}` : "Only you";
        }
        const line = game.querySelector(".my-pick");
        line.hidden = !mine || isPlaying;
        if (line.hidden) return;
        const note = mine.dataset.note ? ` (${mine.dataset.note})` : "";
        line.textContent = `You picked ${mine.dataset.name}${note}`;
    }

    function showMe(slug = readMe()) {
        for (const element of document.querySelectorAll("[data-entry]"))
            element.classList.toggle("me", element.dataset.entry === slug);
        for (const button of document.querySelectorAll("[data-me]")) {
            button.hidden = false;
            button.setAttribute("aria-pressed", String(button.dataset.me === slug));
        }
        for (const game of document.querySelectorAll("details.game")) showMyPick(game);
        const hint = document.querySelector("[data-hint]");
        if (hint) hint.hidden = Boolean(slug);
        // The tab opens your picks, or the list of names until you have chosen yours.
        const mine = document.querySelector("[data-mine]");
        const chooser = `${pool()}/me`;
        mine.href = slug ? `${pool()}/entries/${slug}` : chooser;
        if ([mine.pathname, chooser].includes(location.pathname.toLowerCase()))
            mine.setAttribute("aria-current", "page");
        else mine.removeAttribute("aria-current");
    }

    // Parts as the server sent them. One that hasn't changed stays, so the ticker keeps its place.
    const sent = new Map();
    const parts = (page) => page.querySelectorAll("[data-part]");
    const remember = (part) => sent.set(part.dataset.part, part.outerHTML);
    function replaceParts(page) {
        for (const part of parts(page)) {
            const name = part.dataset.part;
            if (part.outerHTML === sent.get(name)) continue;
            remember(part);
            document.querySelector(`[data-part="${name}"]`)?.replaceWith(part);
        }
    }

    const games = () => [...document.querySelectorAll("details.game")];
    function showOpenAll() {
        const button = document.querySelector("[data-open-all]");
        if (!button) return;
        button.hidden = false;
        button.textContent = games().every((game) => game.open) ? "Hide all picks" : "Show all picks";
    }

    async function refresh() {
        lastTry = Date.now();
        try {
            const response = await fetch(location.href);
            if (response.ok) {
                const page = new DOMParser().parseFromString(await response.text(), "text/html");
                const fresh = page.querySelector("main[data-rendered]");
                if (fresh) {
                    const open = [...document.querySelectorAll("details[open]")].map((game) => game.id);
                    replaceParts(page);
                    for (const id of open) document.getElementById(id)?.setAttribute("open", "");
                    showTimes();
                    showMe();
                    showOpenAll();
                }
            }
        } catch {
            // Offline: the page keeps what it has and tries again.
        }
        schedule();
    }

    // The cache answers with an old page while it fetches a new one, so an old page is asked for
    // again soon, a few times; after that, every minute.
    function schedule() {
        clearTimeout(timer);
        const isQuick = isStale() && quickTries < 3;
        quickTries = isQuick ? quickTries + 1 : 0;
        timer = setTimeout(
            () => document.visibilityState === "visible" && refresh(),
            isQuick ? 4000 : minute,
        );
    }

    // Toggle events don't bubble, so they are caught on the way down.
    document.addEventListener("toggle", showOpenAll, true);
    document.addEventListener("click", (event) => {
        if (event.target.closest("[data-open-all]")) {
            const isOpen = !games().every((game) => game.open);
            for (const game of games()) game.open = isOpen;
            return;
        }
        // A name on the chooser is a link to that entry's picks, which it then goes on to open.
        const choice = event.target.closest("[data-choose]");
        if (choice) {
            writeMe(choice.dataset.choose);
            return;
        }
        const button = event.target.closest("[data-me]");
        if (!button) return;
        const slug = button.getAttribute("aria-pressed") === "true" ? null : button.dataset.me;
        writeMe(slug);
        showMe(slug);
    });

    parts(document).forEach(remember);
    showTimes();
    if (!pool()) return;

    showMe();
    showOpenAll();
    // Chosen on another page: Back can bring this one out of memory as it was before.
    window.addEventListener("pageshow", (event) => event.persisted && showMe());
    window.addEventListener("storage", () => showMe());
    document.addEventListener("visibilitychange", () => {
        if (document.visibilityState === "visible" && Date.now() - lastTry >= minute) refresh();
    });
    if (isStale()) refresh();
    else schedule();
})();
