import type { MetadataRoute } from "next";
import { serverGet } from "@/lib/api";
import type { ProductCard } from "@/lib/types";

export const dynamic = "force-dynamic";

export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
  const base = process.env.NEXT_PUBLIC_SITE_URL ?? "http://localhost:3000";
  const first = await serverGet<{ items: ProductCard[]; total: number; pageSize: number }>("/api/public/products?pageSize=50");
  const pages = await Promise.all(Array.from({length:Math.max(0,Math.ceil(first.total/first.pageSize)-1)},(_,i)=>serverGet<{items:ProductCard[]}>(`/api/public/products?page=${i+2}&pageSize=50`)));
  const paths = ["/", "/about", "/vision", "/products", "/contact", "/enquiry"];
  return [...paths.map(path => ({ url: `${base}${path}`, lastModified: new Date() })),
    ...[...first.items,...pages.flatMap(x=>x.items)].map(product => ({ url: `${base}/products/${product.slug}`, lastModified: new Date() }))];
}
