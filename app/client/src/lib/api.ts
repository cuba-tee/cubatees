// API response types matching CubaTee.API models

export interface MerchandiseSize {
  id: number;
  size: string;
  merchandiseItemId: number;
}

export interface MerchandiseColor {
  id: number;
  color: string;
  merchandiseItemId: number;
}

export interface MerchandiseImage {
  id: number;
  url: string;
  merchandiseItemId: number;
}

export interface MerchandiseItem {
  id: number;
  name: string;
  description: string;
  priceInCents: number;
  currency: string;
  thumbnailUrl: string | null;
  regularImageUrl: string;
  largeImageUrl: string | null;
  imageUrls: MerchandiseImage[];
  colors: MerchandiseColor[];
  sizes: MerchandiseSize[];
}

// UI product shape
export interface Product {
  id: number;
  name: string;
  price: number;
  image: string;
  description: string;
  sizes: string[];
}

function mapMerchandiseToProduct(item: MerchandiseItem): Product {
  return {
    id: item.id,
    name: item.name,
    price: item.priceInCents / 100,
    image: item.regularImageUrl,
    description: item.description,
    sizes: item.sizes.map((s) => s.size),
  };
}

export async function fetchProducts(): Promise<Product[]> {
  const res = await fetch("/get-all-merchandise");
  if (!res.ok) throw new Error("Failed to fetch products");
  const items: MerchandiseItem[] = await res.json();
  return items.map(mapMerchandiseToProduct);
}

export async function startCheckout(
  merchandiseId: number,
  quantity: number,
  size: string,
): Promise<{ url: string }> {
  const res = await fetch("/start-stripe-checkout", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({
      shirts: [{ merchandiseId, quantity, shirtSize: size }],
    }),
  });
  if (!res.ok) {
    const err = await res.json().catch(() => null);
    throw new Error(err?.errorMessage ?? "Checkout failed");
  }
  return res.json();
}
