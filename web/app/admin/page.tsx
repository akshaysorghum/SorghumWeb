"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import AdminShell from "@/components/AdminShell";
import { adminRequest } from "@/lib/api";

type Summary = { newEnquiries: number; thisWeek: number; products: number; latest: { id: string; name: string; companyOrFarm: string; phone: string; status: string; createdAt: string }[] };
export default function DashboardPage() {
  const [data, setData] = useState<Summary>(); const [error, setError] = useState("");
  useEffect(() => { adminRequest<Summary>("/api/admin/dashboard").then(setData).catch(e => setError(e.message)); }, []);
  return <AdminShell><p className="eyebrow">Your workspace</p><h1 className="mt-2 text-3xl font-black">Dashboard</h1><p className="mt-2 text-[#667168]">A quick overview of customer requests and website products.</p>{error && <p className="mt-5 text-red-700" role="alert">{error}</p>}
    <div className="mt-7 grid gap-4 sm:grid-cols-3">{[["New enquiries", data?.newEnquiries], ["Enquiries this week", data?.thisWeek], ["Total products", data?.products]].map(([label, count]) => <div className="card" key={label}><p className="text-sm text-[#667168]">{label}</p><p className="mt-2 text-4xl font-black">{count ?? "—"}</p></div>)}</div>
    <section className="card mt-7"><div className="flex items-center justify-between"><h2 className="text-xl font-bold">Latest enquiries</h2><Link className="font-bold text-[#45864e]" href="/admin/enquiries">View all →</Link></div><div className="mt-4 overflow-x-auto"><table className="w-full min-w-[560px] text-left text-sm"><thead><tr className="border-b text-[#667168]"><th className="py-3">Customer</th><th>Farm / company</th><th>Received</th><th>Status</th></tr></thead><tbody>{data?.latest.map(item => <tr className="border-b last:border-0" key={item.id}><td className="py-3"><Link className="font-bold" href={`/admin/enquiries?id=${item.id}`}>{item.name}</Link></td><td>{item.companyOrFarm}</td><td>{new Date(item.createdAt).toLocaleDateString()}</td><td>{item.status}</td></tr>)}</tbody></table>{data?.latest.length === 0 && <p className="py-5 text-sm text-[#667168]">No enquiries yet.</p>}</div></section>
  </AdminShell>;
}
