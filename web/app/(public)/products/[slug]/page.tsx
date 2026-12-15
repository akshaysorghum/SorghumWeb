import type { Metadata } from "next";
import Link from "next/link";
import { ApiError, assetUrl, serverGet } from "@/lib/api";
import type { Product } from "@/lib/types";

async function getProduct(slug: string) {
  try { return await serverGet<Product>(`/api/public/products/${encodeURIComponent(slug)}`); }
  catch (error) { if (error instanceof ApiError && error.status === 404) return null; throw error; }
}
export async function generateMetadata({ params }: { params: Promise<{ slug: string }> }): Promise<Metadata> {
  const { slug } = await params; const product = await getProduct(slug);
  if (!product) return { title: "Product not found" };
  const company = await serverGet<{ name: string }>("/api/public/company");
  return { title: `${product.seoTitle || product.name} | ${company.name}`, description: product.seoDescription || product.summary, openGraph: { title: product.name, description: product.summary } };
}
export default async function ProductPage({ params }: { params: Promise<{ slug: string }> }) {
  const { slug } = await params; const product = await getProduct(slug);
  if (!product) return <div className="page-wrap section-space"><h1 className="text-3xl font-bold">Product not found</h1><Link className="btn mt-6" href="/products">Back to products</Link></div>;
  const details = [["Suitable crops", product.cropSuitability], ["Target pests or deficiencies", product.targetIssues], ["Application method", product.applicationMethod], ["Dosage", product.dosage], ["Pack sizes", product.packSizes.map(x => x.size).join(", ")], ["Safety and precautions", product.safetyPrecautions]] as const;
  return <article className="page-wrap section-space"><p className="eyebrow">{product.category}</p><h1 className="mt-3 text-5xl font-black">{product.name}</h1><p className="mt-4 max-w-3xl text-lg leading-8 text-[#667168]">{product.summary}</p>{product.images?.[0] && <img className="mt-8 max-h-[460px] w-full rounded-3xl object-cover" src={assetUrl(product.images[0].imageUrl)} alt={product.images[0].caption || product.name} />}<p className="mt-8 max-w-3xl whitespace-pre-line leading-7">{product.description}</p><div className="mt-10 grid gap-4 md:grid-cols-2">{details.map(([title, value]) => <section className="card" key={title}><h2 className="font-bold">{title}</h2><p className="mt-2 whitespace-pre-line text-sm leading-6 text-[#667168]">{value || "Contact us for product guidance."}</p></section>)}</div><p className="mt-8 text-sm text-[#667168]">Always follow the approved product label and local agricultural guidance.</p><Link className="btn mt-6" href={`/enquiry?product=${product.id}`}>Ask about this product</Link></article>;
}
