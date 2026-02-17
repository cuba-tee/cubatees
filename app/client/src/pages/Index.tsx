import { useState } from 'react';
import { Card, CardContent } from '@/components/ui/card';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogHeader } from '@/components/ui/dialog';
import { Instagram, ShoppingCart, Loader2 } from 'lucide-react';
import { toast } from 'sonner';
import { useProducts, useCheckout } from '@/hooks/use-products';
import type { Product } from '@/lib/api';

const Index = () => {
  const { data: products, isLoading, error } = useProducts();
  const checkout = useCheckout();
  const [selectedProduct, setSelectedProduct] = useState<Product | null>(null);
  const [selectedSize, setSelectedSize] = useState<string>("");
  const [isWaving, setIsWaving] = useState(false);

  const handlePurchase = async (product: Product) => {
    if (!selectedSize) {
      toast.error("Please select a size before purchasing");
      return;
    }

    try {
      toast.success("Redirecting to Stripe checkout...");
      const { url } = await checkout.mutateAsync({
        merchandiseId: product.id,
        quantity: 1,
        size: selectedSize,
      });
      window.location.href = url;
    } catch (error) {
      toast.error("Failed to initiate checkout. Please try again.");
    }
  };

  const openProductModal = (product: Product) => {
    setSelectedProduct(product);
    setSelectedSize("");
  };

  const handleLogoClick = () => {
    setIsWaving(true);
    setTimeout(() => setIsWaving(false), 1000);
  };

  return (
    <div className="min-h-screen relative">
      {/* Full Screen Background Image */}
      <div 
        className="fixed inset-0 bg-cover bg-center bg-no-repeat"
        style={{
          backgroundImage: `url('/lovable-uploads/5064f261-8ad4-4c20-8da0-117eac2e13df.png')`
        }}
      />
      
      {/* Logo and Instagram Button (Non-sticky) */}
      <div className="absolute top-6 left-0 right-0 z-20 px-6">
        <div className="flex items-center justify-between max-w-7xl mx-auto">
          <div className="flex items-center">
            <button onClick={handleLogoClick} className="focus:outline-none">
              <img 
                src="/lovable-uploads/baf58cf2-c554-4f58-aa16-af8ac1d264f3.png" 
                alt="Cuba Tee Logo" 
                className={`h-24 w-auto drop-shadow-lg transition-transform duration-1000 ${
                  isWaving ? 'animate-[wave_1s_ease-in-out]' : ''
                }`}
                style={{
                  transformOrigin: 'bottom left'
                }}
              />
            </button>
          </div>
          <Button
            className="flex items-center space-x-2 bg-gradient-to-r from-pink-500 via-purple-500 to-indigo-600 hover:from-pink-600 hover:via-purple-600 hover:to-indigo-700 text-white border-0 shadow-lg transform hover:scale-105 transition-all duration-200 drop-shadow-lg px-6 py-3"
            size="lg"
            onClick={() => window.open('https://instagram.com/cuba.tee', '_blank')}
          >
            <Instagram className="h-5 w-5" />
            <span className="font-bold text-lg">FOLLOW US</span>
          </Button>
        </div>
      </div>

      {/* Products Grid */}
      <section className="pt-32 pb-20 px-6 relative z-10">
        <div className="container mx-auto">
          {isLoading && (
            <div className="flex justify-center py-20">
              <Loader2 className="h-10 w-10 animate-spin text-white" />
            </div>
          )}
          {error && (
            <p className="text-center text-red-400 py-20 text-lg">
              Failed to load products. Is the API running?
            </p>
          )}
          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-8">
            {products?.map((product) => (
              <Card
                key={product.id}
                className="group cursor-pointer transform transition-all duration-300 hover:scale-105 hover:shadow-2xl hover:shadow-pink-200/50 border-0 shadow-xl rounded-3xl overflow-hidden bg-gradient-to-br from-white via-white to-pink-50/30"
                onClick={() => openProductModal(product)}
              >
                <div className="relative overflow-hidden">
                  <img
                    src={product.image}
                    alt={product.name}
                    className="w-full h-96 object-cover transition-transform duration-300 group-hover:scale-110"
                  />
                  <div className="absolute inset-0 bg-gradient-to-t from-transparent via-transparent to-pink-100/20 opacity-0 group-hover:opacity-100 transition-opacity duration-300"></div>
                </div>
              </Card>
            ))}
          </div>
        </div>
      </section>

      {/* Powered by Cafecito Footer */}
      <div className="relative z-10 pb-8">
        <div className="flex items-center justify-center space-x-8">
          <img 
            src="/lovable-uploads/ea9df611-5a87-4057-918f-6854b99b7454.png" 
            alt="Powered Con Cafecito" 
            className="h-20 w-auto drop-shadow-lg" 
          />
          <div className="relative">
            <img 
              src="/lovable-uploads/ee240eac-d7ba-4ab4-a4df-080fc6f09e98.png" 
              alt="Espresso Machine" 
              className="h-24 w-auto drop-shadow-lg animate-[coffee-pour_3s_ease-in-out_infinite]" 
            />
          </div>
        </div>
      </div>

      {/* Product Modal */}
      <Dialog open={!!selectedProduct} onOpenChange={() => setSelectedProduct(null)}>
        {selectedProduct && (
          <DialogContent className="max-w-2xl bg-gradient-to-br from-white via-white to-pink-50/30 border-2 border-pink-200/50">
            <div className="space-y-4">
              {/* Product Image */}
              <img
                src={selectedProduct.image}
                alt={`Model wearing ${selectedProduct.name}`}
                className="w-full h-96 object-cover rounded-xl shadow-lg"
              />

              {/* Description */}
              <p className="text-gray-700 text-sm leading-relaxed">
                {selectedProduct.description}
              </p>

              {/* Size Selection */}
              <div>
                <h4 className="font-semibold mb-3 text-gray-800">Select your size:</h4>
                <div className="flex flex-wrap gap-2">
                  {selectedProduct.sizes.map((size) => (
                    <Button
                      key={size}
                      variant={selectedSize === size ? "default" : "outline"}
                      size="sm"
                      onClick={() => setSelectedSize(size)}
                      className={selectedSize === size 
                        ? "bg-gradient-to-r from-blue-500 to-purple-600 hover:from-blue-600 hover:to-purple-700 text-white shadow-md" 
                        : "border-pink-200 hover:bg-pink-50 hover:border-pink-300"
                      }
                    >
                      {size}
                    </Button>
                  ))}
                </div>
              </div>

              {!selectedSize && (
                <p className="text-red-500 text-sm font-medium">
                  Please select a size to proceed
                </p>
              )}

              {/* Purchase Button */}
              <Button
                onClick={() => handlePurchase(selectedProduct)}
                className="w-full bg-blue-600 hover:bg-blue-700 text-white py-3 text-lg font-semibold shadow-lg transform hover:scale-[1.02] transition-all duration-200"
                disabled={!selectedSize}
              >
                <ShoppingCart className="h-5 w-5 mr-2" />
                Purchase ${selectedProduct.price}
              </Button>
            </div>
          </DialogContent>
        )}
      </Dialog>
    </div>
  );
};

export default Index;
