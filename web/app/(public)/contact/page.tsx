import type { Metadata } from "next";
import { serverGet } from "@/lib/api";
import type { Company } from "@/lib/types";

export async function generateMetadata(): Promise<Metadata> {
  const company = await serverGet<Company>("/api/public/company");
  return { title: "Contact", description: company.tagline, openGraph: { title: `Contact ${company.name}`, description: company.tagline } };
}
export default async function ContactPage() {
  const company = await serverGet<Company>("/api/public/company");
  const whatsapp = company.whatsAppNumber.replace(/\D/g, "");
  return <div className="page-wrap section-space"><p className="eyebrow">We’d love to hear from you</p><h1 className="mt-3 text-5xl font-black">Contact us</h1><div className="mt-8 grid gap-5 md:grid-cols-2"><section className="card"><h2 className="text-xl font-bold">{company.name}</h2><dl className="mt-5 grid gap-4 text-sm"><div><dt className="font-bold">Address</dt><dd className="mt-1 whitespace-pre-line text-[#667168]">{company.address}</dd></div><div><dt className="font-bold">Phone</dt><dd className="mt-1 text-[#667168]">{company.phone}</dd></div><div><dt className="font-bold">Email</dt><dd className="mt-1 text-[#667168]">{company.email}</dd></div><div><dt className="font-bold">Office hours</dt><dd className="mt-1 text-[#667168]">{company.businessHours}</dd></div></dl>{whatsapp && <a className="btn mt-6" href={`https://wa.me/${whatsapp}`} target="_blank" rel="noreferrer">Message us on WhatsApp</a>}<a className="btn btn-light ml-2 mt-6" href="/enquiry">Send an enquiry</a></section>{company.mapUrl && <a className="card flex min-h-64 items-center justify-center bg-[#e8eedb] text-center font-bold text-[#173c2e]" href={company.mapUrl} target="_blank" rel="noreferrer">Open our location in maps ↗</a>}</div></div>;
}
