export interface Product {
  productId: number;
  name: string;
  description: string | null;
  price: number;
  stockQuantity: number;
  categoryId: number;
  categoryName: string;
  isActive: boolean;
  createdAt: string;
}

export interface ProductCreate {
  name: string;
  description: string | null;
  price: number;
  stockQuantity: number;
  categoryId: number;
}

export interface ProductUpdate {
  name: string;
  description: string | null;
  price: number;
  stockQuantity: number;
  categoryId: number;
  isActive: boolean;
}
