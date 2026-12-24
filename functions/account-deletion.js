"use strict";

const { createHash } = require("node:crypto");
const MAX_AGE_SECONDS = 300;
const DAY = 86400000;

function recentlyAuthenticated(authTime, nowSeconds) {
    return Number.isInteger(authTime) && authTime <= nowSeconds &&
        nowSeconds - authTime <= MAX_AGE_SECONDS;
}

function deletionPaths(uid, raw, recordedRanks) {
    const paths = {
        ["nextStopCloudSaves/" + uid]: null,
        ["nextStopLeaderboardIndex/" + uid]: null
    };
    let save;
    try {
        save = typeof raw === "string" ? JSON.parse(raw) : null;
    } catch {
        save = null;
    }
    const name = typeof save?.playerName === "string" ? save.playerName.trim() : "";
    if (name && /^[A-Z0-9]{3}$/.test(save.tag)) {
        const key = createHash("sha256").update(name.normalize("NFC").toUpperCase()).digest("hex");
        // Handle deletion is checked against the current owner separately.
        paths["nextStopHandles/" + key + "/" + save.tag] = null;
    }

    for (const period of ["daily", "weekly", "monthly"]) {
        for (const key of Object.keys(recordedRanks?.[period] ?? {}))
            if (/^\d{4}-\d{2}-\d{2}$/.test(key)) paths["nextStopLeaderboard/" + period + "/" + key + "/" + uid] = null;
    }
    for (const day of Array.isArray(save?.progress?.days) ? save.progress.days : []) {
        const key = day?.date;
        if (typeof key !== "string" || !/^\d{4}-\d{2}-\d{2}$/.test(key)) continue;
        const date = new Date(key + "T00:00:00Z");
        if (!Number.isFinite(date.getTime()) || date.toISOString().slice(0, 10) !== key) continue;
        const monday = new Date(date.getTime() - ((date.getUTCDay() + 6) % 7) * DAY);
        paths["nextStopLeaderboard/daily/" + key + "/" + uid] = null;
        paths["nextStopLeaderboard/weekly/" + monday.toISOString().slice(0, 10) + "/" + uid] = null;
        paths["nextStopLeaderboard/monthly/" + key.slice(0, 7) + "-01/" + uid] = null;
    }
    return paths;
}

module.exports = { deletionPaths, recentlyAuthenticated };
