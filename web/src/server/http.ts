import { NextResponse } from "next/server";
import { StudyError } from "./study";

export function json(data: unknown, status = 200) {
  return NextResponse.json(data, { status, headers: { "cache-control": "no-store" } });
}

export async function guard(fn: () => Promise<Response>) {
  try {
    return await fn();
  } catch (e) {
    if (e instanceof StudyError) return json({ error: e.code, message: e.message }, 409);
    console.error(e);
    return json({ error: "SERVER_ERROR", message: "Something went wrong. Try again." }, 500);
  }
}
