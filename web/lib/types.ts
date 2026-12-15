export type Company = {
  name: string; tagline: string; logoUrl: string; address: string; phone: string;
  whatsAppNumber: string; email: string; socialLinks: string; businessHours: string; mapUrl: string;
};
export type Category = { id?: string; name: string; slug: string; sortOrder?: number };
export type ProductCard = { id: string; name: string; slug: string; summary: string; category: string; categorySlug: string; image?: string };
export type Product = ProductCard & {
  description: string; cropSuitability: string; targetIssues: string; applicationMethod: string;
  dosage: string; safetyPrecautions: string; seoTitle: string; seoDescription: string;
  packSizes: { size: string }[]; images: { imageUrl: string; caption: string }[];
};
