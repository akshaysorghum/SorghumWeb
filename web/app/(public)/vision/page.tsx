import type { Metadata } from "next";
import { serverGet } from "@/lib/api";

export async function generateMetadata(): Promise<Metadata> {
  const company = await serverGet<{ name: string; tagline: string }>("/api/public/company");
  return { title: "Vision and mission", description: company.tagline, openGraph: { title: `${company.name} | Vision and mission`, description: company.tagline } };
}
type Data = { vision: string; mission: string; values: { id: string; icon: string; title: string; description: string }[] };
export default async function VisionPage() {
  const data = await serverGet<Data>("/api/public/vision");
  return <div className="page-wrap section-space"><p className="eyebrow">What guides us</p><h1 className="mt-3 text-5xl font-black">Vision & mission</h1><div className="mt-9 grid gap-5 md:grid-cols-2"><article className="card"><h2 className="text-2xl font-bold">Our vision</h2><p className="mt-4 leading-7 text-[#667168]">{data.vision}</p></article><article className="card"><h2 className="text-2xl font-bold">Our mission</h2><p className="mt-4 leading-7 text-[#667168]">{data.mission}</p></article></div><section className="mt-14"><h2 className="text-3xl font-bold">Our values</h2><div className="mt-6 grid gap-4 md:grid-cols-3">{data.values.map(x => <article className="card" key={x.id}><p className="text-3xl">{x.icon}</p><h3 className="mt-3 text-xl font-bold">{x.title}</h3><p className="mt-2 text-sm leading-6 text-[#667168]">{x.description}</p></article>)}</div></section></div>;
}
