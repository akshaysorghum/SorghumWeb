import type { Metadata } from "next";
import { assetUrl, serverGet } from "@/lib/api";

export async function generateMetadata(): Promise<Metadata> {
  const company = await serverGet<{ name: string; tagline: string }>("/api/public/company");
  return { title: "About us", description: company.tagline, openGraph: { title: `${company.name} | About us`, description: company.tagline } };
}
type About = { story: string; timeline: { id: string; year: string; event: string }[]; team: { id: string; name: string; designation: string; bio: string; photoUrl: string }[]; certifications: { id: string; name: string; caption: string; imageUrl: string }[] };

export default async function AboutPage() {
  const data = await serverGet<About>("/api/public/about");
  return <div className="page-wrap section-space"><p className="eyebrow">About us</p><h1 className="mt-3 text-5xl font-black">Our story</h1><p className="mt-5 max-w-3xl whitespace-pre-line text-lg leading-8 text-[#667168]">{data.story}</p>
    <section className="mt-16"><h2 className="text-3xl font-bold">A journey of growth</h2><div className="mt-6 grid gap-4 md:grid-cols-3">{data.timeline.map(x => <article className="card" key={x.id}><p className="text-2xl font-black text-[#45864e]">{x.year}</p><p className="mt-2">{x.event}</p></article>)}</div></section>
    <section className="mt-16"><h2 className="text-3xl font-bold">The people behind our work</h2><div className="mt-6 grid gap-4 md:grid-cols-3">{data.team.map(x => <article className="card" key={x.id}>{x.photoUrl && <img className="mb-5 aspect-square w-full rounded-xl object-cover" src={assetUrl(x.photoUrl)} alt={x.name} />}<h3 className="text-xl font-bold">{x.name}</h3><p className="mt-1 text-sm font-semibold text-[#45864e]">{x.designation}</p><p className="mt-3 text-sm leading-6 text-[#667168]">{x.bio}</p></article>)}</div></section>
    <section className="mt-16"><h2 className="text-3xl font-bold">Certifications and licenses</h2><div className="mt-6 grid gap-4 sm:grid-cols-2 md:grid-cols-4">{data.certifications.map(x => <article className="card" key={x.id}>{x.imageUrl && <img className="mb-4 h-32 w-full object-contain" src={assetUrl(x.imageUrl)} alt={x.name} />}<p className="font-bold">{x.name}</p><p className="mt-1 text-sm text-[#667168]">{x.caption}</p></article>)}</div></section>
  </div>;
}
