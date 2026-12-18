"use client";

import type { DeskState, adminData, recentEvents } from "@/server/views";

export type Live = { desk: DeskState; events: Awaited<ReturnType<typeof recentEvents>> };
export type Data = Awaited<ReturnType<typeof adminData>> & {
  connect: { mcpUrl: string | null; deskUrl: string; storage: string; photos: string; phonePush: boolean };
};

export async function post(action: string, body: Record<string, unknown> = {}) {
  const res = await fetch("/api/admin/action", {
    method: "POST",
    headers: { "content-type": "application/json" },
    body: JSON.stringify({ action, ...body }),
  });
  const data = (await res.json().catch(() => ({}))) as Record<string, unknown> & { message?: string };
  if (!res.ok) throw new Error(data.message ?? "That did not work.");
  return data;
}
