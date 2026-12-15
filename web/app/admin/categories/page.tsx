"use client";

import { useEffect, useState } from "react";
import AdminShell from "@/components/AdminShell";
import { adminRequest } from "@/lib/api";

type Category={id:string;name:string;slug:string;sortOrder:number};
export default function CategoriesPage(){
  const [items,setItems]=useState<Category[]>([]);const [id,setId]=useState("");const [name,setName]=useState("");const [slug,setSlug]=useState("");const [order,setOrder]=useState(0);const [message,setMessage]=useState("");const [error,setError]=useState("");
  async function load(){try{setItems(await adminRequest<Category[]>("/api/admin/categories"));}catch(e){setError(e instanceof Error?e.message:"Categories could not be loaded.");}}
  useEffect(()=>{void load();},[]);
  function edit(x:Category){setId(x.id);setName(x.name);setSlug(x.slug);setOrder(x.sortOrder);setMessage("");}
  async function save(e:React.FormEvent){e.preventDefault();setError("");setMessage("");try{const result=await adminRequest<{message?:string}>(id?`/api/admin/categories/${id}`:"/api/admin/categories",{method:id?"PUT":"POST",body:JSON.stringify({name,slug,sortOrder:order})});setMessage(result?.message??"Category saved.");setId("");setName("");setSlug("");setOrder(0);await load();}catch(e){setError(e instanceof Error?e.message:"Category could not be saved.");}}
  async function remove(x:Category){if(!confirm(`Delete the ${x.name} category?`))return;try{await adminRequest(`/api/admin/categories/${x.id}`,{method:"DELETE"});setMessage("Category deleted.");await load();}catch(e){setError(e instanceof Error?e.message:"Category could not be deleted.");}}
  return <AdminShell><p className="eyebrow">Website content</p><h1 className="mt-2 text-3xl font-black">Product categories</h1><p className="mt-2 text-[#667168]">Keep products organized with clear categories.</p><div className="mt-6 grid items-start gap-5 lg:grid-cols-2"><form className="card grid gap-4" onSubmit={save}><h2 className="text-xl font-bold">{id?"Update category":"Add category"}</h2><label className="field">Category name<input required value={name} onChange={e=>setName(e.target.value)} /></label><label className="field">Web address<input placeholder="Created from category name" value={slug} onChange={e=>setSlug(e.target.value)} /></label><label className="field">Display order<input type="number" value={order} onChange={e=>setOrder(Number(e.target.value))} /></label>{message&&<p className="text-green-800">{message}</p>}{error&&<p className="text-red-700">{error}</p>}<button className="btn w-fit">{id?"Save category":"Add category"}</button></form><section className="card"><h2 className="text-xl font-bold">Current categories</h2><div className="mt-4 grid gap-2">{items.map(x=><div className="flex justify-between rounded-xl border p-3" key={x.id}><span>{x.name}</span><span className="flex gap-3"><button className="font-bold text-[#45864e]" onClick={()=>edit(x)}>Edit</button><button className="font-bold text-red-700" onClick={()=>void remove(x)}>Delete</button></span></div>)}</div></section></div></AdminShell>;
}
