import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { DashboardService } from '../../api/DashboardService'
import { StorageService } from '../../api/StorageService'
import AuditLedger from '../../components/AuditLedger'

export default function ReportsPage({ canReadAudit }: { canReadAudit: boolean }) {
  const [locationId, setLocationId] = useState<number>()
  const locations = useQuery({
    queryKey: ['locations-hierarchy'],
    queryFn: () => new StorageService().getLocations(),
    retry: 1,
  })
  const metrics = useQuery({
    queryKey: ['dashboard-metrics', locationId],
    queryFn: () => new DashboardService().getMetrics(locationId),
    retry: 1,
  })
  const data = metrics.data
  const health = data ? [
    { label: 'Safe', percent: data.safeStockPercentage, color: 'bg-emerald-500' },
    { label: 'Expiring soon', percent: data.expiringSoonPercentage, color: 'bg-amber-400' },
    { label: 'Expired', percent: data.expiredPercentage, color: 'bg-rose-400' },
  ] : []

  function exportHealth() {
    if (!data || metrics.isError) return
    const rows = ['Expiration category,Percent of inventory lines', ...health.map(row => `${row.label},${row.percent}`)]
    const file = new Blob([rows.join('\r\n') + '\r\n'], { type: 'text/csv;charset=utf-8' })
    const url = URL.createObjectURL(file)
    const link = document.createElement('a')
    link.href = url
    link.download = `inventory-health-${locationId === undefined ? 'all-locations' : 'location-' + locationId}.csv`
    document.body.appendChild(link)
    link.click()
    link.remove()
    setTimeout(() => URL.revokeObjectURL(url), 0)
  }

  return (
    <div className="mx-auto max-w-[1400px]">
      <div className="mb-7 flex flex-wrap items-end justify-between gap-4">
        <div>
          <h1 className="text-[20px] font-semibold tracking-[-0.04em] text-slate-950">Reports &amp; Analytics</h1>
          <p className="mt-1 text-sm text-slate-600">Current inventory by location</p>
        </div>
        <div className="flex items-end gap-2">
          <label className="flex flex-col gap-1 text-xs text-slate-600">
            Location
            <select
              value={locationId ?? ''}
              onChange={event => setLocationId(event.target.value === '' ? undefined : Number(event.target.value))}
              className="h-9 rounded-lg border border-slate-300 bg-white px-3 text-sm text-slate-800"
            >
              <option value="">All locations</option>
              {locations.data?.map(location => <option key={location.id} value={location.id}>{location.name}</option>)}
            </select>
          </label>
          <button type="button" disabled={!data || metrics.isError} onClick={exportHealth}
            className="h-9 rounded-lg bg-slate-950 px-3 text-sm font-semibold text-white disabled:opacity-50">
            Export inventory CSV
          </button>
        </div>
      </div>
      {locations.isError && <p role="status" className="mb-4 text-sm text-amber-800">Location choices could not be loaded.</p>}
      <section className="rounded-xl border border-slate-200 bg-white p-5">
        <h2 className="font-semibold text-slate-900">Inventory health and expiration</h2>
        <p className="mt-1 text-sm text-slate-600">Share of inventory lines in each expiration category.</p>
        {metrics.isPending && <p role="status" className="mt-4 text-sm text-slate-600">Loading inventory…</p>}
        {metrics.isError && <p role="alert" className="mt-4 text-sm text-amber-800">Inventory figures could not be loaded.</p>}
        {data && !metrics.isError && <dl className="mt-5 grid gap-4 sm:grid-cols-3">
          {health.map(row => <div key={row.label}>
            <dt className="text-sm text-slate-700">{row.label}</dt>
            <dd className="mt-1 font-semibold text-slate-950">{row.percent}%</dd>
            <div className="mt-2 h-2 overflow-hidden rounded-full bg-slate-100" aria-hidden="true">
              <div className={`h-full ${row.color}`} style={{ width: `${row.percent}%` }} />
            </div>
          </div>)}
        </dl>}
      </section>
      <p className="mt-4 text-sm text-slate-600">Savings, waste reduction, and monthly consumption figures are unavailable.</p>
      {canReadAudit && <div className="mt-6"><AuditLedger /></div>}
    </div>
  )
}
