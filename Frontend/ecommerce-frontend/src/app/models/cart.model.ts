export interface Cart {
  cartId: number;
  items: CartItem[];
  totalAmount: number;
  createdAt?: string;
}

export interface CartItem {
  cartItemId: number;
  productId: number;
  productName: string;
  productDescription?: string | null;
  productImageUrl?: string | null;
  quantity: number;
  unitPrice: number;
  subtotal: number;
}

export interface AddCartItemRequest {
  productId: number;
  quantity: number;
}

export interface UpdateCartItemRequest {
  quantity: number;
}
