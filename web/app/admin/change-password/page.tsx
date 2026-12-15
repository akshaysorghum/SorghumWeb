"use client";

import { useState } from "react";
import { adminRequest } from "@/lib/api";

export default function ChangePasswordPage() {
  const [currentPassword, setCurrent] = useState(""); const [newPassword, setNext] = useState("");
  const [confirm, setConfirm] = useState(""); const [error, setError] = useState("");
  async function submit(event: React.FormEvent) {
    event.preventDefault(); setError("");
    if (newPassword !== confirm) { setError("The new passwords do not match."); return; }
    try { await adminRequest("/api/admin/auth/change-password", { method: "POST", body: JSON.stringify({ currentPassword, newPassword }) }); window.location.assign("/admin/login"); }
    catch (reason) { setError(reason instanceof Error ? reason.message : "The password could not be changed."); }
  }
  return <main className="grid min-h-screen place-items-center bg-[#f7f6ef] p-5"><section className="card w-full max-w-md"><p className="eyebrow">One more step</p><h1 className="mt-2 text-3xl font-black">Choose a new password</h1><p className="mt-2 text-sm text-[#667168]">Use at least 12 characters with uppercase, lowercase, a number and a symbol.</p><form className="mt-6 grid gap-4" onSubmit={submit}><label className="field">Temporary password<input required type="password" value={currentPassword} onChange={e => setCurrent(e.target.value)} /></label><label className="field">New password<input required minLength={12} type="password" value={newPassword} onChange={e => setNext(e.target.value)} /></label><label className="field">Confirm new password<input required type="password" value={confirm} onChange={e => setConfirm(e.target.value)} /></label><button className="btn">Update password</button></form>{error && <p className="mt-4 text-sm text-red-700" role="alert">{error}</p>}</section></main>;
}
