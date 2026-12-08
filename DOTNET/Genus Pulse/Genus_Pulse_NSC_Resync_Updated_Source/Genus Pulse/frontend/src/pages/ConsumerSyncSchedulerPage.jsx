import { useEffect, useState } from 'react'
import { Clock, RefreshCw, Save, CheckCircle2, XCircle } from 'lucide-react'
import { consumerSyncScheduleApi } from '../api/client'
import { useAuthStore } from '../store/authStore'

function getBrowserTimeZone() {
  return Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC'
}

export default function ConsumerSyncSchedulerPage() {
  const { selectedProfile } = useAuthStore()
  const [schedule, setSchedule] = useState({
    enabled: false,
    scheduleType: 'Daily',
    scheduleInterval: 2,
    intervalUnit: 'Minutes',
    monthlyDay: 1,
    runAtLocalTime: '02:00',
    timeZoneId: getBrowserTimeZone()
  })
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [lastRun, setLastRun] = useState(null)
  const [watchingRun, setWatchingRun] = useState(false)

  useEffect(() => {
    let active = true
    consumerSyncScheduleApi.get()
      .then(saved => {
        if (!active || !saved) return
        setSchedule({
          enabled: saved.enabled,
          scheduleType: saved.scheduleType ?? 'Daily',
          scheduleInterval: saved.scheduleInterval ?? 2,
          intervalUnit: saved.intervalUnit ?? 'Minutes',
          monthlyDay: saved.monthlyDay ?? 1,
          runAtLocalTime: saved.runAtLocalTime,
          timeZoneId: saved.timeZoneId
        })
        setLastRun(saved)
      })
      .catch(e => {
        if (active) {
          setError(
            e.response?.data?.message ||
            'Unable to load the consumer sync schedule.'
          )
        }
      })
      .finally(() => {
        if (active) setLoading(false)
      })

    return () => {
      active = false
    }
  }, [])

  useEffect(() => {
    if (!watchingRun) return undefined

    let active = true
    let attempts = 0
    const intervalId = window.setInterval(async () => {
      attempts += 1
      try {
        const saved = await consumerSyncScheduleApi.get()
        if (!active || !saved) return

        setLastRun(saved)
        if (saved.lastRunStatus && saved.lastRunStatus !== 'Running') {
          setWatchingRun(false)
        }
      } catch {
        if (active) setWatchingRun(false)
      }

      if (attempts >= 60) setWatchingRun(false)
    }, 5000)

    return () => {
      active = false
      window.clearInterval(intervalId)
    }
  }, [watchingRun])

  const save = async event => {
    event.preventDefault()
    setSaving(true)
    setError('')
    setNotice('')
    try {
      const result = await consumerSyncScheduleApi.save(schedule)
      setLastRun(result.data)
      setWatchingRun(result.immediateRunQueued)
      setNotice(result.immediateRunQueued
        ? `Schedule saved. The initial sync has been queued; future syncs will run ${recurrenceDescription.toLowerCase()}.`
        : result.data.enabled
          ? `Schedule updated. Automatic sync will run ${recurrenceDescription.toLowerCase()}.`
          : 'Schedule saved and automatic sync is paused.')
    } catch (e) {
      setError(
        e.response?.data?.message ||
        'Unable to save the consumer sync schedule.'
      )
    } finally {
      setSaving(false)
    }
  }

  const formattedLastRun = lastRun?.lastRunAtUtc
    ? new Date(lastRun.lastRunAtUtc).toLocaleString(undefined, {
      dateStyle: 'medium',
      timeStyle: 'short',
      timeZone: schedule.timeZoneId
    })
    : 'No scheduled run recorded yet'
  const recurrenceDescription = schedule.scheduleType === 'Interval'
    ? `Every ${schedule.scheduleInterval} ${schedule.intervalUnit.toLowerCase()}`
    : schedule.scheduleType === 'Monthly'
      ? `Monthly on ${schedule.monthlyDay === 0 ? 'the last day' : `day ${schedule.monthlyDay}`} at ${schedule.runAtLocalTime}`
      : `Daily at ${schedule.runAtLocalTime}`

  return (
    <div className="animate-fade-in-up">
      <div className="page-header">
        <div>
          <h1 className="page-title flex items-center gap-2">
            <Clock size={22} />
            Consumer Sync Scheduler
          </h1>
          <p className="page-subtitle">
            Automatically push consumers missing from the Consumer Portal.
          </p>
        </div>
      </div>

      {error && (
        <div className="mb-4 flex items-center gap-2 rounded-xl border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
          <XCircle size={16} />
          {error}
        </div>
      )}

      {notice && (
        <div className="mb-4 flex items-center gap-2 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-700" role="status">
          <CheckCircle2 size={16} />
          {notice}
        </div>
      )}

      <div className="grid grid-cols-1 gap-4 lg:grid-cols-3">
        <form onSubmit={save} className="card p-5 lg:col-span-2">
          <h2 className="text-sm font-bold text-gray-800">Schedule settings</h2>
          <p className="mt-1 text-xs text-gray-500">
            {selectedProfile
              ? `Database profile: ${selectedProfile.projectName} — ${selectedProfile.targetEnvironment}`
              : 'The schedule applies to the database profile selected at sign-in.'}
          </p>

          <label className="mt-6 flex items-start gap-3">
            <input
              type="checkbox"
              checked={schedule.enabled}
              disabled={loading || saving}
              onChange={event => setSchedule(current => ({
                ...current,
                enabled: event.target.checked
              }))}
              className="mt-0.5"
            />
            <span>
              <span className="block text-sm font-semibold text-gray-800">
                Enable automatic sync
              </span>
              <span className="mt-1 block text-xs text-gray-500">
                When enabled, all currently missing consumers are pushed once on activation, then checked on this schedule.
              </span>
            </span>
          </label>

          <div className="mt-5 grid max-w-2xl grid-cols-1 gap-4 sm:grid-cols-2">
            <div>
              <label htmlFor="consumer-sync-frequency" className="mb-1.5 block text-xs font-semibold text-gray-600">
                Repeat
              </label>
              <select
                id="consumer-sync-frequency"
                value={schedule.scheduleType}
                disabled={loading || saving}
                onChange={event => setSchedule(current => ({
                  ...current,
                  scheduleType: event.target.value
                }))}
                className="w-full rounded-lg border border-gray-200 bg-white px-3 py-2 text-sm text-gray-800"
              >
                <option value="Interval">Every interval</option>
                <option value="Daily">Daily</option>
                <option value="Monthly">Monthly</option>
              </select>
            </div>

            {schedule.scheduleType === 'Interval' ? (
              <>
                <div>
                  <label htmlFor="consumer-sync-interval" className="mb-1.5 block text-xs font-semibold text-gray-600">
                    Run every
                  </label>
                  <input
                    id="consumer-sync-interval"
                    type="number"
                    min="1"
                    max="10000"
                    required
                    value={schedule.scheduleInterval}
                    disabled={loading || saving}
                    onChange={event => setSchedule(current => ({
                      ...current,
                      scheduleInterval: Number(event.target.value)
                    }))}
                    className="w-full rounded-lg border border-gray-200 bg-white px-3 py-2 text-sm text-gray-800"
                  />
                </div>
                <div>
                  <label htmlFor="consumer-sync-interval-unit" className="mb-1.5 block text-xs font-semibold text-gray-600">
                    Interval unit
                  </label>
                  <select
                    id="consumer-sync-interval-unit"
                    value={schedule.intervalUnit}
                    disabled={loading || saving}
                    onChange={event => setSchedule(current => ({
                      ...current,
                      intervalUnit: event.target.value
                    }))}
                    className="w-full rounded-lg border border-gray-200 bg-white px-3 py-2 text-sm text-gray-800"
                  >
                    <option value="Minutes">Minutes</option>
                    <option value="Hours">Hours</option>
                  </select>
                </div>
              </>
            ) : (
              <>
                {schedule.scheduleType === 'Monthly' && (
                  <div>
                    <label htmlFor="consumer-sync-month-day" className="mb-1.5 block text-xs font-semibold text-gray-600">
                      Day of month
                    </label>
                    <select
                      id="consumer-sync-month-day"
                      value={schedule.monthlyDay}
                      disabled={loading || saving}
                      onChange={event => setSchedule(current => ({
                        ...current,
                        monthlyDay: Number(event.target.value)
                      }))}
                      className="w-full rounded-lg border border-gray-200 bg-white px-3 py-2 text-sm text-gray-800"
                    >
                      {Array.from({ length: 28 }, (_, index) => index + 1).map(day => (
                        <option key={day} value={day}>{day}</option>
                      ))}
                      <option value="0">Last day of the month</option>
                    </select>
                  </div>
                )}
                <div>
                  <label htmlFor="consumer-sync-time" className="mb-1.5 block text-xs font-semibold text-gray-600">
                    Run time
                  </label>
                  <input
                    id="consumer-sync-time"
                    type="time"
                    required
                    value={schedule.runAtLocalTime}
                    disabled={loading || saving}
                    onChange={event => setSchedule(current => ({
                      ...current,
                      runAtLocalTime: event.target.value
                    }))}
                    className="w-full rounded-lg border border-gray-200 bg-white px-3 py-2 text-sm text-gray-800"
                  />
                </div>
              </>
            )}
          </div>

          {schedule.scheduleType !== 'Interval' && (
            <p className="mt-1.5 text-xs text-gray-500">
              Time zone: {schedule.timeZoneId}
            </p>
          )}

          <div className="mt-5 rounded-lg bg-blue-50 px-3 py-2.5 text-xs leading-5 text-blue-800">
            Schedule: {recurrenceDescription}. Time zone: {schedule.timeZoneId}. The schedule applies only to the selected database profile.
          </div>

          <button
            type="submit"
            disabled={loading || saving}
            className="btn-primary mt-5"
            style={{
              background: 'var(--app-accent)',
              color: 'var(--app-accent-foreground)',
              opacity: loading || saving ? 0.6 : 1
            }}
          >
            {saving ? <RefreshCw size={14} className="animate-spin" /> : <Save size={14} />}
            {saving ? 'Saving...' : 'Save schedule'}
          </button>
        </form>

        <section className="card p-5">
          <h2 className="text-sm font-bold text-gray-800">Last run</h2>
          <p className="mt-2 text-sm text-gray-700">{formattedLastRun}</p>
          {watchingRun && (
            <p className="mt-2 text-xs text-blue-700" role="status">
              Sync queued. Waiting for the job to start...
            </p>
          )}
          {lastRun?.lastRunStatus && (
            <p className="mt-2 text-xs font-semibold text-gray-600">
              Status: {lastRun.lastRunStatus}
            </p>
          )}
          {lastRun?.lastRunAtUtc && (
            <div className="mt-4 grid grid-cols-1 gap-2 text-xs text-gray-600">
              <p>{lastRun.lastAddedCount.toLocaleString()} added</p>
              <p>{lastRun.lastAlreadyPresentCount.toLocaleString()} already present</p>
              <p>{lastRun.lastFailedCount.toLocaleString()} failed</p>
            </div>
          )}
          {lastRun?.lastError && (
            <p className="mt-4 rounded-lg bg-red-50 p-3 text-xs text-red-700">
              {lastRun.lastError}
            </p>
          )}
        </section>
      </div>
    </div>
  )
}
