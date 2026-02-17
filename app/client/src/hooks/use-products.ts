import { useQuery, useMutation } from "@tanstack/react-query";
import { fetchProducts, startCheckout } from "@/lib/api";

export function useProducts() {
  return useQuery({
    queryKey: ["products"],
    queryFn: fetchProducts,
  });
}

export function useCheckout() {
  return useMutation({
    mutationFn: (vars: { merchandiseId: number; quantity: number; size: string }) =>
      startCheckout(vars.merchandiseId, vars.quantity, vars.size),
  });
}
