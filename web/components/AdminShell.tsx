"use client";

import Link from "next/link";
import { useEffect, useState } from "react";
import { usePathname } from "next/navigation";
import { adminRequest } from "@/lib/api";

const links = [
  ["/admin", "Dashboard", "all"], ["/admin/enquiries", "Customer enquiries", "sales"],
  ["/admin/company", "Company profile", "content"], ["/admin/content", "Home, about and values", "content"],
  ["/admin/products", "Products", "content"], ["/admin/categories", "Product categories", "content"],
  ["/admin/activity", "Activity log", "super"], ["/admin/users", "Users and roles", "super"],
] as const;

export default function AdminShell({ children }: Readonly<{ children: React.ReactNode }>) {
  const path = usePathname();
  const [roles, setRoles] = useState<string[]>([]);
  useEffect(() => {
    adminRequest<{ roles: string[] }>("/api/admin/auth/me").then(result => setRoles(result.roles)).catch(() => undefined);
    let timer: ReturnType<typeof setTimeout>;
    const expire = () => {
      void adminRequest("/api/admin/auth/logout", { method: "POST" }).finally(() => window.location.assign("/admin/login"));
    };
    const reset = () => { clearTimeout(timer); timer = setTimeout(expire, 25 * 60 * 1000); };
    ["pointerdown", "keydown", "touchstart"].forEach(event => window.addEventListener(event, reset));
    reset();
    return () => { clearTimeout(timer); ["pointerdown", "keydown", "touchstart"].forEach(event => window.removeEventListener(event, reset)); };
  }, []);
  async function logout() {
    try { await adminRequest("/api/admin/auth/logout", { method: "POST" }); }
    finally { window.location.assign("/admin/login"); }
  }
  return <div className="min-h-screen bg-[#f7f6ef] md:grid md:grid-cols-[250px_1fr]">
    <aside className="bg-[#173c2e] p-5 text-white md:min-h-screen">
      <Link href="/admin" className="text-xl font-black">Sorghum admin</Link>
      <p className="mt-1 text-xs text-white/60">Simple tools for your team</p>
      <nav className="mt-8 grid gap-2" aria-label="Admin navigation">{links.filter(([, , role]) => role === "all" || (role === "sales" && roles.some(x => x === "Sales" || x === "SuperAdmin")) || (role === "content" && roles.some(x => x === "ContentEditor" || x === "SuperAdmin")) || (role === "super" && roles.includes("SuperAdmin"))).map(([href, label]) => <Link key={href} className={`rounded-xl px-4 py-3 text-sm font-semibold ${path === href ? "bg-white/15" : "text-white/75 hover:bg-white/10"}`} href={href}>{label}</Link>)}</nav>
      <button className="mt-8 rounded-xl border border-white/30 px-4 py-3 text-sm font-bold" onClick={logout}>Sign out</button>
    </aside>
    <main className="min-w-0 p-5 md:p-9">{children}</main>
  </div>;
}
