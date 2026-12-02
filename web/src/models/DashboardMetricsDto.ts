export interface DashboardMetricsDto {
    totalInventoryValue: number | null;
    totalInventoryValueExact?: `${number}`;
    expiringSoonCount: number;
    activeLowStockAlertsCount: number;
    pendingRestocksCount: number;
    safeStockPercentage: number;
    expiringSoonPercentage: number;
    expiredPercentage: number;
}
