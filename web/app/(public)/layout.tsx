import Link from "next/link";
import { assetUrl, serverGet } from "@/lib/api";
import type { Company } from "@/lib/types";

export default async function PublicLayout({ children }: Readonly<{ children: React.ReactNode }>) {
  const company = await serverGet<Company>("/api/public/company");
  const socialLinks = company.socialLinks.split(/\r?\n/).map(line => {
    const [label, address] = line.includes("|") ? line.split("|", 2) : ["", line];
    try { const url = new URL(address.trim()); return url.protocol === "https:" ? { label: label.trim() || url.hostname, href: url.toString() } : null; }
    catch { return null; }
  }).filter((link): link is { label: string; href: string } => link !== null);
  return <>
    <header className="sticky top-0 z-30 border-b border-[#e5e8df] bg-[#f7f6ef]/95 backdrop-blur">
      <div className="page-wrap flex min-h-[76px] items-center justify-between gap-5">
        <Link href="/" className="flex items-center gap-2 text-xl font-black tracking-tight text-[#173c2e]">{company.logoUrl && <img className="h-10 w-10 object-contain" src={assetUrl(company.logoUrl)} alt="" />}{company.name}</Link>
        <nav className="hidden items-center gap-6 text-sm font-semibold md:flex" aria-label="Main navigation">
          <Link href="/about">About</Link><Link href="/vision">Vision & Mission</Link><Link href="/products">Products</Link><Link href="/contact">Contact</Link>
        </nav>
        <details className="relative md:hidden"><summary className="cursor-pointer rounded-full border border-[#d6ddd2] px-4 py-2 text-sm font-bold">Menu</summary><nav className="absolute right-0 top-12 z-40 grid w-48 gap-3 rounded-xl border bg-white p-4 text-sm font-semibold shadow-xl" aria-label="Mobile navigation"><Link href="/about">About</Link><Link href="/vision">Vision & Mission</Link><Link href="/products">Products</Link><Link href="/contact">Contact</Link></nav></details>
        <Link className="btn text-sm" href="/enquiry">Send an enquiry</Link>
      </div>
    </header>
    <main>{children}</main>
    <footer className="bg-[#173c2e] py-12 text-white">
      <div className="page-wrap grid gap-8 md:grid-cols-3">
        <div><p className="text-xl font-black">{company.name}</p><p className="mt-2 max-w-sm text-sm text-white/75">{company.tagline}</p></div>
        <div className="grid gap-2 text-sm"><Link href="/about">About us</Link><Link href="/products">Products</Link><Link href="/contact">Contact</Link></div>
        <div className="text-sm text-white/80"><p>{company.address}</p><p className="mt-2">{company.phone}</p><p>{company.email}</p><p className="mt-2">{company.businessHours}</p>{socialLinks.length>0&&<div className="mt-3 flex flex-wrap gap-3">{socialLinks.map(link=><a key={link.href} href={link.href} target="_blank" rel="noreferrer">{link.label}</a>)}</div>}</div>
      </div>
      {company.whatsAppNumber && <a className="fixed bottom-5 right-5 z-40 rounded-full bg-[#1f9d55] px-5 py-3 font-bold text-white shadow-lg" href={`https://wa.me/${company.whatsAppNumber.replace(/\D/g, "")}`} target="_blank" rel="noreferrer">WhatsApp us</a>}
    </footer>
  </>;
}
