export interface UpdateItemDto {
  name: string;
  sku: string;
  lotNumber: string;
  expirationDate?: string | null;
  quantity: number;
  expectedQuantity?: number;
  expectedRevision?: string;
  minimumThreshold: number;
  unitCost: number;
  category: string;
  type: number; // 0 = Consumable, 1 = Reusable
}
