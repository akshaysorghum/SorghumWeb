import type { Metadata } from "next";
import Link from "next/link";
import { assetUrl, serverGet } from "@/lib/api";
import type { ProductCard, Category } from "@/lib/types";

export async function generateMetadata(): Promise<Metadata> {
  const company = await serverGet<{ name: string; tagline: string }>("/api/public/company");
  return { title: "Products", description: company.tagline, openGraph: { title: `${company.name} products`, description: company.tagline } };
}
type ProductList = { items: ProductCard[]; categories: Category[]; total: number };
export default async function ProductsPage({ searchParams }: { searchParams: Promise<{ category?: string; q?: string; page?: string }> }) {
  const params = await searchParams;
  const query = new URLSearchParams();
  if (params.category) query.set("category", params.category);
  if (params.q) query.set("search", params.q);
  const page = Math.max(1, Number(params.page) || 1);
  query.set("page", String(page));
  const data = await serverGet<ProductList>(`/api/public/products?${query}`);
  return <div className="page-wrap section-space"><p className="eyebrow">Solutions for your fields</p><h1 className="mt-3 text-5xl font-black">Our products</h1>
    <form className="mt-8 flex flex-wrap gap-3" action="/products"><input className="min-w-[220px] rounded-full border border-[#d6ddd2] bg-white px-5 py-3" name="q" defaultValue={params.q} placeholder="Search products" /><select className="rounded-full border border-[#d6ddd2] bg-white px-5 py-3" name="category" defaultValue={params.category ?? ""}><option value="">All categories</option>{data.categories.map(x => <option value={x.slug} key={x.slug}>{x.name}</option>)}</select><button className="btn" type="submit">Search</button></form>
    <p className="mt-4 text-sm text-[#667168]">{data.total} products found</p>
    <div className="mt-6 grid gap-5 sm:grid-cols-2 lg:grid-cols-3">{data.items.map(x => <Link className="card transition hover:-translate-y-1" href={`/products/${x.slug}`} key={x.id}>{x.image && <img className="mb-5 h-48 w-full rounded-xl object-cover" src={assetUrl(x.image)} alt={x.name} />}<p className="eyebrow">{x.category}</p><h2 className="mt-2 text-xl font-bold">{x.name}</h2><p className="mt-2 text-sm leading-6 text-[#667168]">{x.summary}</p></Link>)}</div>
    {data.items.length === 0 && <p className="card mt-6">No published products match this search. Try another category or search term.</p>}
    {data.total > 12 && <nav className="mt-8 flex justify-between" aria-label="Product pages">{page>1?<Link className="btn btn-light" href={`/products?${new URLSearchParams({ ...(params.category?{category:params.category}:{}), ...(params.q?{q:params.q}:{}), page:String(page-1) })}`}>Previous page</Link>:<span/>}{page*12<data.total&&<Link className="btn" href={`/products?${new URLSearchParams({ ...(params.category?{category:params.category}:{}), ...(params.q?{q:params.q}:{}), page:String(page+1) })}`}>Next page</Link>}</nav>}
  </div>;
}
