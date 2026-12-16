(() => {
    const databaseName = "PeerToPeerLendingOffline";
    const storeName = "encrypted-cache";
    let databasePromise;

    function openDatabase() {
        if (!databasePromise) {
            databasePromise = new Promise((resolve, reject) => {
                const request = indexedDB.open(databaseName, 1);
                request.onupgradeneeded = () => request.result.createObjectStore(storeName);
                request.onsuccess = () => resolve(request.result);
                request.onerror = () => reject(request.error);
            });
        }

        return databasePromise;
    }

    async function read(identity) {
        const database = await openDatabase();
        return new Promise((resolve, reject) => {
            const transaction = database.transaction(storeName, "readonly");
            const request = transaction.objectStore(storeName).get(identity);
            request.onsuccess = () => resolve(request.result);
            request.onerror = () => reject(request.error);
        });
    }

    async function write(identity, record) {
        const database = await openDatabase();
        return new Promise((resolve, reject) => {
            const transaction = database.transaction(storeName, "readwrite");
            transaction.objectStore(storeName).put(record, identity);
            transaction.oncomplete = () => resolve();
            transaction.onerror = () => reject(transaction.error);
            transaction.onabort = () => reject(transaction.error);
        });
    }

    window.ptplCache = {
        async load(identity) {
            const record = await read(identity);
            if (!record) {
                return null;
            }

            const clearText = await crypto.subtle.decrypt(
                { name: "AES-GCM", iv: record.iv },
                record.key,
                record.cipherText);
            return new TextDecoder().decode(clearText);
        },

        async save(identity, value) {
            const current = await read(identity);
            const key = current?.key ?? await crypto.subtle.generateKey(
                { name: "AES-GCM", length: 256 },
                false,
                ["encrypt", "decrypt"]);
            const iv = crypto.getRandomValues(new Uint8Array(12));
            const cipherText = await crypto.subtle.encrypt(
                { name: "AES-GCM", iv },
                key,
                new TextEncoder().encode(value));
            await write(identity, { key, iv, cipherText });
        }
    };
})();
