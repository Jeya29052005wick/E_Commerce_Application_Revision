export interface Category {
  categoryId: number;
  name: string;
  description: string | null;
  isActive: boolean;
  createdAt: string;
}

export interface CategoryCreate {
  name: string;
  description: string | null;
}

export interface CategoryUpdate {
  name: string;
  description: string | null;
  isActive: boolean;
}
