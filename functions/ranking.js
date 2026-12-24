"use strict";

const { createHash } = require("node:crypto");
const DAY = 86400000;
const DAILY_CAP = 20000;

function dateFromKey(key) {
    if (typeof key !== "string" || !/^\d{4}-\d{2}-\d{2}$/.test(key)) return null;
    const date = new Date(key + "T00:00:00Z");
    return Number.isFinite(date.getTime()) && dateKey(date) === key ? date : null;
}

function dateKey(date) {
    return date.toISOString().slice(0, 10);
}

function rankRows(value, now) {
    if (typeof value !== "string" || value.length > 500000) return null;
    let snapshot;
    try {
        snapshot = JSON.parse(value);
    } catch {
        return null;
    }

    const profile = typeof snapshot?.playerName === "string" ? snapshot.playerName.trim() : null;
    const { tag, pronouns } = snapshot ?? {};
    if (snapshot?.reserved !== true || !profile || profile.length > 24 || !/^[A-Z0-9]{3}$/.test(tag) ||
        !Number.isInteger(pronouns) || pronouns < 0 || pronouns > 2 ||
        !Array.isArray(snapshot.progress?.days)) return null;

    const utcToday = dateFromKey(dateKey(now));
    const firstDate = dateKey(new Date(utcToday.getTime() - 32 * DAY));
    const lastDate = dateKey(new Date(utcToday.getTime() + DAY));
    const days = new Map();
    for (const day of snapshot.progress.days) {
        if (!dateFromKey(day?.date) || day.date < firstDate || day.date > lastDate) continue;
        const { steps, simulatedSteps = 0 } = day;
        if (!Number.isInteger(steps) || steps < 0 || steps > DAILY_CAP ||
            !Number.isInteger(simulatedSteps) || simulatedSteps < 0 || simulatedSteps > steps) return null;
        const real = steps - simulatedSteps;
        days.set(day.date, Math.max(real, days.get(day.date) ?? 0));
    }

    const rows = new Map();
    const sum = (start, end) => [...days].reduce((total, [key, steps]) =>
        key >= start && key <= end ? total + steps : total, 0);
    for (const offset of [-1, 0, 1]) {
        const date = new Date(utcToday.getTime() + offset * DAY);
        const end = dateKey(date);
        const week = new Date(date.getTime() - ((date.getUTCDay() + 6) % 7) * DAY);
        const month = new Date(Date.UTC(date.getUTCFullYear(), date.getUTCMonth(), 1));
        for (const [period, start] of [["daily", end], ["weekly", dateKey(week)], ["monthly", dateKey(month)]]) {
            const path = period + "/" + start;
            const steps = Math.max(rows.get(path)?.steps ?? 0, sum(start, end));
            if (steps > 0) rows.set(path, { name: profile + "#" + tag, steps, pronoun: pronouns });
        }
    }

    const nameKey = createHash("sha256").update(profile.normalize("NFC").toUpperCase()).digest("hex");
    return { nameKey, rows, tag };
}

module.exports = { rankRows };
