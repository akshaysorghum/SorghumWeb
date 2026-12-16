"use client";

import { useEffect, useState } from "react";
import AdminShell from "@/components/AdminShell";
import ImageUpload from "@/components/ImageUpload";
import { adminRequest, assetUrl } from "@/lib/api";
import type { Category } from "@/lib/types";

type Product = { id: string; name: string; slug: string; summary: string; description: string; categoryId: string; cropSuitability: string; targetIssues: string; applicationMethod: string; dosage: string; safetyPrecautions: string; seoTitle: string; seoDescription: string; isFeatured: boolean; isPublished: boolean; sortOrder: number; images: { imageUrl: string }[]; packSizes: { size: string }[] };
type AdminCategory = Category & { id: string };
type Draft = Omit<Product,"id"|"images"|"packSizes"> & { images: string[]; packSizes: string[] };
const empty: Draft = { name:"", slug:"", summary:"", description:"", categoryId:"", cropSuitability:"", targetIssues:"", applicationMethod:"", dosage:"", safetyPrecautions:"", seoTitle:"", seoDescription:"", isFeatured:false, isPublished:false, sortOrder:0, images:[], packSizes:[] };
const tabs = ["Basic info","Usage details","Images","SEO"] as const;
export default function ProductsAdminPage() {
  const [products,setProducts] = useState<Product[]>([]); const [categories,setCategories] = useState<AdminCategory[]>([]);
  const [draft,setDraft] = useState<Draft>(empty); const [selected,setSelected] = useState<string>();
  const [tab,setTab] = useState<(typeof tabs)[number]>("Basic info"); const [error,setError] = useState(""); const [message,setMessage] = useState("");
  async function load() {
    try { const [p,c] = await Promise.all([adminRequest<Product[]>("/api/admin/products"),adminRequest<AdminCategory[]>("/api/admin/categories")]); setProducts(p); setCategories(c); }
    catch(e) { setError(e instanceof Error ? e.message : "Products could not be loaded."); }
  }
  useEffect(() => { void load(); },[]);
  function set<K extends keyof Draft>(key: K,value: Draft[K]) { setDraft(x => ({...x,[key]:value})); }
  function edit(product: Product) {
    setSelected(product.id);
    const {id,images,packSizes,...rest}=product;
    setDraft({...empty,...rest,images:images?.map(x=>x.imageUrl) ?? [],packSizes:packSizes?.map(x=>x.size) ?? []});
    setTab("Basic info"); setMessage(""); setError("");
  }
  function duplicate(product: Product) { edit(product); setSelected(undefined); setDraft(x=>({...x,name:`${x.name} copy`,slug:`${x.slug}-copy`,isPublished:false})); setMessage("A copy is ready. Save it as a new product."); }
  async function save(event: React.FormEvent) {
    event.preventDefault(); setError(""); setMessage("");
    try {
      const path=selected?`/api/admin/products/${selected}`:"/api/admin/products";
      const response=await adminRequest<{message?:string}>(path,{method:selected?"PUT":"POST",body:JSON.stringify(draft)});
      setMessage(response?.message ?? "Product saved."); setSelected(undefined); setDraft(empty); await load();
    } catch(e) { setError(e instanceof Error?e.message:"Product could not be saved."); }
  }
  async function remove(product: Product) {
    if(!window.confirm(`Delete “${product.name}”? It will be removed from the public product list.`)) return;
    try { await adminRequest(`/api/admin/products/${product.id}`,{method:"DELETE"}); setMessage("Product deleted."); await load(); }
    catch(e) { setError(e instanceof Error?e.message:"Product could not be deleted."); }
  }
  return <AdminShell><p className="eyebrow">Website content</p><h1 className="mt-2 text-3xl font-black">Products</h1><p className="mt-2 text-[#667168]">Add a product in a few simple steps. Unpublished products stay hidden from visitors.</p>
    <div className="mt-6 grid items-start gap-5 xl:grid-cols-[.8fr_1.2fr]"><section className="card"><div className="flex items-center justify-between"><h2 className="text-xl font-bold">Your products</h2><button className="btn text-sm" onClick={()=>{setSelected(undefined);setDraft(empty);setTab("Basic info");}}>Add product</button></div><div className="mt-4 grid gap-2">{products.map(x=><div key={x.id} className="flex items-center justify-between gap-2 rounded-xl border border-[#e6e8df] p-3"><button className="min-w-0 text-left" onClick={()=>edit(x)}><span className="block truncate font-bold">{x.name}</span><span className="text-xs text-[#667168]">{x.isPublished?"Published":"Draft"}</span></button><div className="flex gap-2"><button className="text-sm font-bold text-[#45864e]" onClick={()=>duplicate(x)}>Duplicate</button><button className="text-sm font-bold text-red-700" onClick={()=>void remove(x)}>Delete</button></div></div>)}</div></section>
      <form className="card grid gap-5" onSubmit={save}><div className="flex flex-wrap gap-2 border-b pb-3">{tabs.map(x=><button type="button" className={`rounded-full px-4 py-2 text-sm font-bold ${tab===x?"bg-[#173c2e] text-white":"bg-[#f0f2eb]"}`} key={x} onClick={()=>setTab(x)}>{x}</button>)}</div>
        {tab==="Basic info"&&<div className="form-grid"><label className="field">Product name<input required value={draft.name} onChange={e=>set("name",e.target.value)} /></label><label className="field">Category<select required value={draft.categoryId} onChange={e=>set("categoryId",e.target.value)}><option value="">Choose category</option>{categories.map(x=><option key={x.id} value={x.id}>{x.name}</option>)}</select></label><label className="field md:col-span-2">Short description<textarea required value={draft.summary} onChange={e=>set("summary",e.target.value)} /></label><label className="field md:col-span-2">Full product description<textarea value={draft.description} onChange={e=>set("description",e.target.value)} /></label><label className="field">Web address / slug<input placeholder="Created from product name" value={draft.slug} onChange={e=>set("slug",e.target.value)} /></label><label className="field">Display order<input type="number" value={draft.sortOrder} onChange={e=>set("sortOrder",Number(e.target.value))} /></label><label className="flex items-center gap-2"><input type="checkbox" checked={draft.isFeatured} onChange={e=>set("isFeatured",e.target.checked)} />Show as a featured product</label><label className="flex items-center gap-2"><input type="checkbox" checked={draft.isPublished} onChange={e=>set("isPublished",e.target.checked)} />Publish on the website</label></div>}
        {tab==="Usage details"&&<div className="form-grid">{([["Suitable crops","cropSuitability"],["Target pests or deficiencies","targetIssues"],["Application method","applicationMethod"],["Dosage","dosage"],["Safety and precautions","safetyPrecautions"]] as const).map(([label,key])=><label className="field" key={key}>{label}<textarea value={draft[key]} onChange={e=>set(key,e.target.value)} /></label>)}<label className="field md:col-span-2">Pack sizes (one per line)<textarea value={draft.packSizes.join("\n")} onChange={e=>set("packSizes",e.target.value.split("\n"))} /></label></div>}
        {tab==="Images"&&<div className="grid gap-4"><ImageUpload value={draft.images[0]??""} onUploaded={url=>set("images",[...draft.images,url])} onRemoved={()=>set("images",draft.images.slice(1))} /><p className="text-sm text-[#667168]">Image preview appears before upload. Each image is saved as an optimized WebP file.</p>{draft.images.map(url=><div className="flex items-center gap-3" key={url}><img className="h-16 w-16 rounded-lg object-cover" src={assetUrl(url)} alt="Product image" /><button className="text-sm text-red-700" type="button" onClick={()=>set("images",draft.images.filter(x=>x!==url))}>Remove image</button></div>)}</div>}
        {tab==="SEO"&&<div className="form-grid"><label className="field">Search result title<input value={draft.seoTitle} onChange={e=>set("seoTitle",e.target.value)} /></label><label className="field">Search result description<textarea value={draft.seoDescription} onChange={e=>set("seoDescription",e.target.value)} /></label></div>}
        {message&&<p className="text-green-800" role="status">{message}</p>}{error&&<p className="text-red-700" role="alert">{error}</p>}<button className="btn w-fit" disabled={!categories.length}>{selected?"Save changes":"Save product"}</button>{!categories.length&&<p className="text-sm text-amber-800">Create a product category before adding products.</p>}
      </form>
    </div>
  </AdminShell>;
}
