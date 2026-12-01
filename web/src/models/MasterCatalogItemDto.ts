export interface MasterCatalogItemDto {
    id: number;
    revision?: string;
    name: string;
    sku: string;
    category: string;
    quantity: number;
    location: string;
    expirationDate: string;
    expirationTimestamp?: string | null;
    status: string;
    lotNumber?: string;
    minimumThreshold?: number;
    unitCost?: number;
    type?: number;
}