"use client";

import { useState } from "react";
import { publicBase } from "@/lib/api";
import type { ProductCard } from "@/lib/types";

type Props = { products: ProductCard[]; selectedProduct?: string; whatsAppNumber: string };
type Fields = { name: string; companyOrFarm: string; phone: string; email: string; city: string; state: string; productId: string; quantityRequired: string; message: string; website: string };
const initial: Fields = { name: "", companyOrFarm: "", phone: "", email: "", city: "", state: "", productId: "", quantityRequired: "", message: "", website: "" };
export default function EnquiryForm({ products, selectedProduct, whatsAppNumber }: Props) {
  const [fields, setFields] = useState({ ...initial, productId: selectedProduct ?? "" });
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [whatsAppUrl, setWhatsAppUrl] = useState("");
  const [submitted, setSubmitted] = useState(false);
  function change(field: keyof Fields, value: string) { setFields(current => ({ ...current, [field]: value })); }

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault(); setError("");
    const form = event.currentTarget;
    if (!form.reportValidity()) return;
    setBusy(true);
    const tab = window.open("about:blank", "_blank");
    const productName = products.find(item => item.id === fields.productId)?.name ?? "Not specified";
    const message = [
      "Hello Sorghum, I would like to enquire about:",
      `Name: ${fields.name}`, `Farm / company: ${fields.companyOrFarm}`, `Phone: ${fields.phone}`,
      `Email: ${fields.email || "Not provided"}`, `City / state: ${fields.city}, ${fields.state}`,
      `Product: ${productName}`, `Quantity needed: ${fields.quantityRequired}`, `Message: ${fields.message}`,
    ].join("\n");
    try {
      const response = await fetch(`${publicBase}/api/public/enquiries`, {
        method: "POST", headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ ...fields, email: fields.email || null, productId: fields.productId || null }),
      });
      if (!response.ok) {
        const body = await response.json().catch(() => null);
        throw new Error(body?.errors ? Object.values(body.errors).flat().join(" ") : body?.detail ?? "We couldn’t send your enquiry. Please check the information and try again.");
      }
      const businessNumber = whatsAppNumber.replace(/\D/g, "");
      const url = businessNumber ? `https://wa.me/${businessNumber}?text=${encodeURIComponent(message)}` : "";
      setWhatsAppUrl(url);
      setSubmitted(true);
      if (url && tab) tab.location.href = url;
      else tab?.close();
    } catch (reason) {
      tab?.close();
      setError(reason instanceof Error ? reason.message : "Something went wrong. Please try again.");
    } finally { setBusy(false); }
  }

  if (submitted) return <div className="card mt-8 max-w-2xl"><p className="eyebrow">Enquiry received</p><h2 className="mt-3 text-3xl font-bold">Thank you, {fields.name}</h2><p className="mt-3 leading-7 text-[#667168]">Your enquiry has been saved.{whatsAppUrl ? " WhatsApp should have opened in a new tab; use the button below if it did not." : " The company has not configured a WhatsApp number yet."}</p>{whatsAppUrl && <a className="btn mt-6" href={whatsAppUrl} target="_blank" rel="noreferrer">Open WhatsApp again</a>}</div>;

  return <form className="card mt-8 max-w-3xl" onSubmit={submit}>
    <div className="form-grid">
      <label className="field">Your name<input required maxLength={120} value={fields.name} onChange={e => change("name", e.target.value)} autoComplete="name" /></label>
      <label className="field">Company or farm name<input required maxLength={160} value={fields.companyOrFarm} onChange={e => change("companyOrFarm", e.target.value)} /></label>
      <label className="field">Phone (include country code)<input required type="tel" inputMode="tel" pattern="^\+?[0-9\s()-]{7,20}$" placeholder="+91 98765 43210" value={fields.phone} onChange={e => change("phone", e.target.value)} autoComplete="tel" /></label>
      <label className="field">Email (optional)<input type="email" maxLength={254} value={fields.email} onChange={e => change("email", e.target.value)} autoComplete="email" /></label>
      <label className="field">City<input required maxLength={100} value={fields.city} onChange={e => change("city", e.target.value)} /></label>
      <label className="field">State<input required maxLength={100} value={fields.state} onChange={e => change("state", e.target.value)} /></label>
      <label className="field">Product of interest<select value={fields.productId} onChange={e => change("productId", e.target.value)}><option value="">Not sure yet</option>{products.map(item => <option value={item.id} key={item.id}>{item.name}</option>)}</select></label>
      <label className="field">Quantity needed<input required maxLength={100} placeholder="For example, 10 packs" value={fields.quantityRequired} onChange={e => change("quantityRequired", e.target.value)} /></label>
      <label className="field md:col-span-2">How can we help?<textarea required maxLength={3000} value={fields.message} onChange={e => change("message", e.target.value)} /></label>
      <label aria-hidden="true" className="absolute -left-[10000px] h-px w-px overflow-hidden">Leave this field empty<input tabIndex={-1} autoComplete="off" value={fields.website} onChange={e => change("website", e.target.value)} /></label>
    </div>
    {error && <p className="mt-4 rounded-lg bg-red-50 p-3 text-sm text-red-800" role="alert">{error}</p>}
    <button className="btn mt-6" disabled={busy} type="submit">{busy ? "Sending…" : "Send enquiry"}</button>
    <p className="mt-3 text-xs text-[#667168]">Your details help our team respond to your request. Please do not include sensitive personal information.</p>
  </form>;
}
