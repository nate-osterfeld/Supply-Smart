export interface InventoryItemDto {
    id: number;
    revision?: string;
    name: string;
    sku: string;
    lotNumber: string;
    expirationDate: string;
    expirationTimestamp?: string | null;
    quantity: number;
    minimumThreshold: number;
    unitCost: number;
    statuses: string[];
    category: string;
    type: number;
}