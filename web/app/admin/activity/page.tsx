"use client";

import { useEffect, useState } from "react";
import AdminShell from "@/components/AdminShell";
import { adminRequest } from "@/lib/api";

type Activity={id:string;userName:string;action:string;entityName:string;details:string;createdAt:string};
export default function ActivityPage(){const [rows,setRows]=useState<Activity[]>([]);const [error,setError]=useState("");useEffect(()=>{adminRequest<Activity[]>("/api/admin/activity").then(setRows).catch(e=>setError(e.message));},[]);return <AdminShell><p className="eyebrow">Team activity</p><h1 className="mt-2 text-3xl font-black">Activity log</h1><p className="mt-2 text-[#667168]">A record of recent changes made by your team.</p><section className="card mt-6 overflow-x-auto">{error&&<p className="text-red-700">{error}</p>}<table className="w-full min-w-[620px] text-left text-sm"><thead><tr className="border-b text-[#667168]"><th className="py-3">Who</th><th>What changed</th><th>Details</th><th>When</th></tr></thead><tbody>{rows.map(x=><tr className="border-b last:border-0" key={x.id}><td className="py-3">{x.userName}</td><td>{x.action} · {x.entityName}</td><td>{x.details}</td><td>{new Date(x.createdAt).toLocaleString()}</td></tr>)}</tbody></table></section></AdminShell>}
