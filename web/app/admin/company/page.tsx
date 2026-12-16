"use client";

import { useEffect, useState } from "react";
import AdminShell from "@/components/AdminShell";
import ImageUpload from "@/components/ImageUpload";
import { adminRequest } from "@/lib/api";
import type { Company } from "@/lib/types";

const blank: Company & { story: string; vision: string; mission: string } = { name: "", tagline: "", logoUrl: "", address: "", phone: "", whatsAppNumber: "", email: "", socialLinks: "", businessHours: "", story: "", mapUrl: "", vision: "", mission: "" };
export default function CompanyPage() {
  const [data, setData] = useState(blank); const [message, setMessage] = useState(""); const [error, setError] = useState("");
  useEffect(() => { adminRequest<typeof blank>("/api/admin/company").then(x => x && setData({ ...blank, ...x })).catch(e => setError(e.message)); }, []);
  function set(key: keyof typeof blank, value: string) { setData(x => ({ ...x, [key]: value })); }
  async function save(event: React.FormEvent) {
    event.preventDefault(); setMessage(""); setError("");
    try { const result = await adminRequest<{ message: string }>("/api/admin/company", { method: "PUT", body: JSON.stringify(data) }); setMessage(result.message); }
    catch (e) { setError(e instanceof Error ? e.message : "Changes could not be saved."); }
  }
  return <AdminShell><p className="eyebrow">Website content</p><h1 className="mt-2 text-3xl font-black">Company profile</h1><p className="mt-2 text-[#667168]">These details appear on the public website. Use plain text; no code is needed.</p>
    <form className="card mt-6 max-w-4xl grid gap-5" onSubmit={save}><div className="form-grid">{([["Company name","name"],["Tagline","tagline"],["Phone number","phone"],["WhatsApp number","whatsAppNumber"],["Email","email"],["Business hours","businessHours"],["Address","address"],["Map link","mapUrl"],["Social links","socialLinks"],["Company story","story"],["Vision statement","vision"],["Mission statement","mission"]] as const).map(([label,key]) => <label className="field" key={key}>{label}{["address","story","socialLinks","vision","mission"].includes(key) ? <textarea value={data[key]} onChange={e => set(key,e.target.value)} /> : <input value={data[key]} onChange={e => set(key,e.target.value)} />}{key==="socialLinks"&&<span className="text-xs font-normal">Add one HTTPS link per line. You can also use “Label | link”.</span>}</label>)}</div><div className="field"><span>Company logo</span><ImageUpload value={data.logoUrl} onUploaded={url => set("logoUrl",url)} onRemoved={() => set("logoUrl","")} /></div>{message && <p className="text-green-800" role="status">{message}</p>}{error && <p className="text-red-700" role="alert">{error}</p>}<button className="btn w-fit">Save company details</button></form>
  </AdminShell>;
}
