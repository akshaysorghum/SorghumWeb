"use client";

import { useState } from "react";
import { adminRequest } from "@/lib/api";

export default function ResetPasswordForm({ email: initialEmail, token }: { email: string; token: string }) {
  const [email, setEmail] = useState(initialEmail);
  const [password, setPassword] = useState("");
  const [confirmation, setConfirmation] = useState("");
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  async function submit(event: React.FormEvent) {
    event.preventDefault(); setError(""); setMessage("");
    if (!token) { setError("This reset link is incomplete. Request a new one."); return; }
    if (password !== confirmation) { setError("The passwords do not match."); return; }
    try { const result = await adminRequest<{ message: string }>("/api/admin/auth/reset-password", { method: "POST", body: JSON.stringify({ email, token, newPassword: password }) }); setMessage(result.message); }
    catch (reason) { setError(reason instanceof Error ? reason.message : "The password could not be reset."); }
  }
  return <main className="grid min-h-screen place-items-center bg-[#f7f6ef] p-5"><section className="card w-full max-w-md"><p className="eyebrow">Account recovery</p><h1 className="mt-2 text-3xl font-black">Set a new password</h1><form className="mt-6 grid gap-4" onSubmit={submit}><label className="field">Email address<input required type="email" value={email} onChange={e => setEmail(e.target.value)} /></label><label className="field">New password<input required minLength={12} type="password" value={password} onChange={e => setPassword(e.target.value)} /></label><label className="field">Confirm password<input required type="password" value={confirmation} onChange={e => setConfirmation(e.target.value)} /></label><button className="btn">Reset password</button></form>{message&&<p className="mt-4 text-green-800" role="status">{message} <a className="font-bold underline" href="/admin/login">Sign in</a></p>}{error&&<p className="mt-4 text-red-700" role="alert">{error}</p>}</section></main>;
}
