"use client";

import { useState } from "react";
import { adminRequest } from "@/lib/api";

export default function LoginPage() {
  const [email, setEmail] = useState(""); const [password, setPassword] = useState("");
  const [error, setError] = useState(""); const [busy, setBusy] = useState(false);
  async function submit(event: React.FormEvent) {
    event.preventDefault(); setError(""); setBusy(true);
    try {
      const result = await adminRequest<{ mustChangePassword: boolean }>("/api/admin/auth/login", { method: "POST", body: JSON.stringify({ email, password }) });
      window.location.assign(result.mustChangePassword ? "/admin/change-password" : "/admin");
    } catch (reason) { setError(reason instanceof Error ? reason.message : "Sign-in failed. Try again."); }
    finally { setBusy(false); }
  }
  async function forgot() {
    if (!email) { setError("Enter your email address first, then choose Forgot password."); return; }
    try { const result = await adminRequest<{ message: string }>("/api/admin/auth/forgot-password", { method: "POST", body: JSON.stringify({ email }) }); setError(result.message); }
    catch (reason) { setError(reason instanceof Error ? reason.message : "Password reset could not be requested."); }
  }
  return <main className="grid min-h-screen place-items-center bg-[#f7f6ef] p-5"><section className="card w-full max-w-md">
    <p className="eyebrow">Sorghum admin</p><h1 className="mt-2 text-3xl font-black">Welcome back</h1><p className="mt-2 text-sm text-[#667168]">Sign in to update website content and respond to enquiries.</p>
    <form className="mt-6 grid gap-4" onSubmit={submit}><label className="field">Email address<input required type="email" autoComplete="username" value={email} onChange={e => setEmail(e.target.value)} /></label><label className="field">Password<input required type="password" autoComplete="current-password" value={password} onChange={e => setPassword(e.target.value)} /></label><button className="btn w-full" disabled={busy}>{busy ? "Signing in…" : "Sign in"}</button></form>
    <button className="mt-4 text-sm font-bold text-[#45864e]" onClick={() => void forgot()}>Forgot password?</button>
    {error && <p className="mt-4 rounded-lg bg-amber-50 p-3 text-sm text-amber-900" role="status">{error}</p>}
  </section></main>;
}
