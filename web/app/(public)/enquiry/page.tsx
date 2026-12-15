import type { Metadata } from "next";
import { serverGet } from "@/lib/api";
import type { Company, ProductCard } from "@/lib/types";
import EnquiryForm from "@/components/EnquiryForm";

export async function generateMetadata(): Promise<Metadata> {
  const company = await serverGet<Company>("/api/public/company");
  return { title: "Send an enquiry", description: company.tagline, openGraph: { title: `Contact ${company.name}`, description: company.tagline } };
}
type ProductList = { items: ProductCard[] };
export default async function EnquiryPage({ searchParams }: { searchParams: Promise<{ product?: string }> }) {
  const [first, company, params] = await Promise.all([serverGet<ProductList & {total:number;pageSize:number}>("/api/public/products?page=1&pageSize=50"), serverGet<Company>("/api/public/company"), searchParams]);
  const pages = Math.ceil(first.total / first.pageSize);
  const rest = await Promise.all(Array.from({length:Math.max(0,pages-1)},(_,i)=>serverGet<ProductList>(`/api/public/products?page=${i+2}&pageSize=50`)));
  const products = [...first.items,...rest.flatMap(x=>x.items)];
  return <section className="page-wrap section-space"><p className="eyebrow">{company.name}</p><h1 className="mt-3 text-5xl font-black">Send an enquiry</h1><p className="mt-4 max-w-2xl text-[#667168]">{company.tagline}</p><EnquiryForm products={products} selectedProduct={params.product} whatsAppNumber={company.whatsAppNumber} /></section>;
}
