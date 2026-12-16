(() => {
    let nextId = 0;
    const handlers = new Map();

    window.ptplConnectivity = {
    register(dotnetReference) {
        const notify = () => dotnetReference.invokeMethodAsync(
            "HandleConnectivityChanged",
            navigator.onLine);

        const id = ++nextId;
        window.addEventListener("online", notify);
        window.addEventListener("offline", notify);
        handlers.set(id, notify);
        void notify();
        return id;
    },
    unregister(id) {
        const notify = handlers.get(id);
        if (notify) {
            window.removeEventListener("online", notify);
            window.removeEventListener("offline", notify);
            handlers.delete(id);
        }
    }
    };
})();
