import Link from "next/link";
import { assetUrl, serverGet } from "@/lib/api";
import type { Company } from "@/lib/types";
import type { ProductCard } from "@/lib/types";

type HomeData = { hero: { headline: string; subheadline: string; imageUrl: string; callToAction: string } | null; stats: { label: string; value: string }[]; featuredProducts: ProductCard[]; introduction: string | null };

export async function generateMetadata() {
  const company = await serverGet<Company>("/api/public/company");
  return { title: "Home", description: company.tagline, openGraph: { title: company.name, description: company.tagline } };
}

export default async function HomePage() {
  const data = await serverGet<HomeData>("/api/public/home");
  const company = await serverGet<{ name: string; tagline: string }>("/api/public/company");
  return <>
    <section className="relative overflow-hidden bg-[#173c2e] text-white">
      {data.hero?.imageUrl && <div className="absolute inset-0 bg-cover bg-center opacity-20" style={{ backgroundImage: `url(${assetUrl(data.hero.imageUrl)})` }} />}
      <div className="page-wrap relative grid min-h-[520px] items-center gap-10 py-20 md:grid-cols-[1.2fr_.8fr]">
        <div><p className="eyebrow !text-[#d7ed9f]">{company.name}</p><h1 className="mt-5 max-w-3xl text-5xl font-black leading-[1.06] tracking-tight md:text-7xl">{data.hero?.headline}</h1><p className="mt-6 max-w-xl text-lg leading-8 text-white/80">{data.hero?.subheadline}</p><Link className="btn btn-light mt-8" href="/products">{data.hero?.callToAction}</Link></div>
        <div className="hidden rounded-[30px] border border-white/15 bg-white/5 p-8 md:block"><p className="text-sm uppercase tracking-[.2em] text-[#d7ed9f]">{company.name}</p><p className="mt-5 text-3xl font-semibold leading-snug">{company.tagline}</p></div>
      </div>
    </section>
    <section className="page-wrap section-space">
      <div className="max-w-3xl"><p className="eyebrow">{company.name}</p><h2 className="mt-3 text-3xl font-bold md:text-4xl">{company.tagline}</h2><p className="mt-4 whitespace-pre-line leading-7 text-[#667168]">{data.introduction}</p></div>
      <div className="mt-9 grid gap-4 sm:grid-cols-3">{data.stats.map((stat) => <div className="card" key={stat.label}><p className="text-4xl font-black text-[#45864e]">{stat.value}</p><p className="mt-2 text-sm font-semibold text-[#667168]">{stat.label}</p></div>)}</div>
    </section>
    <section className="bg-white py-16">
      <div className="page-wrap"><div className="flex items-end justify-between gap-5"><div><p className="eyebrow">Discover</p><h2 className="mt-2 text-3xl font-bold">Featured products</h2></div><Link className="font-bold text-[#45864e]" href="/products">Browse all products →</Link></div>
        <div className="mt-8 grid gap-5 md:grid-cols-3">{data.featuredProducts.map((item) => <Link className="card transition hover:-translate-y-1" href={`/products/${item.slug}`} key={item.id}><p className="eyebrow">{item.category}</p><h3 className="mt-3 text-xl font-bold">{item.name}</h3><p className="mt-2 text-sm leading-6 text-[#667168]">{item.summary}</p></Link>)}</div>
      </div>
    </section>
    <section className="page-wrap section-space"><div className="rounded-[26px] bg-[#d7ed9f] p-8 md:p-12"><p className="eyebrow">{company.name}</p><h2 className="mt-3 max-w-2xl text-3xl font-black md:text-4xl">{company.tagline}</h2><Link className="btn mt-6" href="/enquiry">{data.hero?.callToAction}</Link></div></section>
  </>;
}
