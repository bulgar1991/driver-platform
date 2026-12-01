import { DatePipe, DecimalPipe } from '@angular/common'
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
} from '@angular/core'
import { toObservable, toSignal } from '@angular/core/rxjs-interop'
import { RouterLink } from '@angular/router'
import { MatFormField } from '@angular/material/form-field'
import { MatInput } from '@angular/material/input'
import { MatOption, MatSelect } from '@angular/material/select'
import { catchError, combineLatest, finalize, of, switchMap } from 'rxjs'
import { DriverPayLine, DriverPayRide } from '@/core/models'
import { AdminFleetService } from '@/core/services/admin-fleet.service'
import {
  addMonths,
  isMonth,
  splitMonth,
  thisMonthInOffice,
} from '@/core/utils/month'
import { problemMessage } from '@/core/utils/problem'
import { todayInOffice } from '@/core/utils/local-time'
import { IconComponent } from '@/shared/components/icon/icon.component'
import { MoneyPipe } from '@/shared/pipes/money.pipe'
import { DatePickerDirective } from '@/shared/components/date-picker'
import { StatusBadgeComponent } from '@/shared/components/status-badge/status-badge.component'
import { CURRENCY_LABEL } from '@/core/currency'

/**
 * /admin/driver-pay — what each driver earned in a month, from the pay typed on their completed
 * rides, and below it every ride of the month (all drivers, day by day) with its pay to type.
 */
@Component({
  selector: 'app-driver-pay',
  imports: [
    DatePickerDirective,
    MatFormField,
    MatInput,
    DecimalPipe,
    DatePipe,
    MatSelect,
    MatOption,
    StatusBadgeComponent,
    RouterLink,
    IconComponent,
    MoneyPipe,
  ],
  templateUrl: './driver-pay.component.html',
  styleUrl: './driver-pay.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DriverPayComponent {
  private readonly api = inject(AdminFleetService)

  protected readonly tx = {
    pay: (reference: string) =>
      $localize`Driver pay for ${reference}:reference:`,
  }
  protected readonly currency = CURRENCY_LABEL
  protected readonly month = signal(thisMonthInOffice())
  /** Bumped after a pay change so the totals and the rides are read again. */
  private readonly reload = signal(0)
  /** The rides list for one driver only; null: everyone. */
  protected readonly driverFilter = signal<string | null>(null)
  protected readonly payState = signal<Record<string, string>>({})
  protected readonly loading = signal(true)
  protected readonly error = signal<string | null>(null)

  protected readonly lines = toSignal(
    combineLatest([toObservable(this.month), toObservable(this.reload)]).pipe(
      switchMap(([month]) => {
        const [year, m] = splitMonth(month)
        this.loading.set(true)
        this.error.set(null)
        return this.api.driverPay(year, m).pipe(
          catchError(err => {
            this.error.set(problemMessage(err))
            return of<DriverPayLine[]>([])
          }),
          finalize(() => this.loading.set(false))
        )
      })
    ),
    { initialValue: [] as DriverPayLine[] }
  )

  protected readonly rides = toSignal(
    combineLatest([toObservable(this.month), toObservable(this.reload)]).pipe(
      switchMap(([month]) => {
        const [year, m] = splitMonth(month)
        return this.api
          .driverPayRides(year, m)
          .pipe(catchError(() => of<DriverPayRide[]>([])))
      })
    ),
    { initialValue: [] as DriverPayRide[] }
  )

  /** The month's rides, day by day, for everyone or one driver. */
  protected readonly days = computed(() => {
    const driver = this.driverFilter()
    const byDay = new Map<string, DriverPayRide[]>()
    for (const r of this.rides()) {
      if (driver && r.driverId !== driver) continue
      const day = r.pickupAt.slice(0, 10)
      byDay.set(day, [...(byDay.get(day) ?? []), r])
    }
    return [...byDay.entries()].map(([date, rides]) => ({
      date,
      rides,
      pay: rides.reduce((t, r) => t + (r.driverPay ?? 0), 0),
    }))
  })

  /** The month as a classic calendar, Monday → Sunday: each day with its rides and their pay. */
  protected readonly monthWeeks = computed(() => {
    const month = this.month()
    const byDay = new Map(this.days().map(d => [d.date, d]))
    const [y, m] = splitMonth(month)
    const last = `${month}-${String(new Date(Date.UTC(y, m, 0)).getUTCDate()).padStart(2, '0')}`
    const addDay = (d: string, n: number) =>
      new Date(Date.parse(d + 'T00:00:00Z') + n * 86_400_000)
        .toISOString()
        .slice(0, 10)
    const first = `${month}-01`
    const weekday = new Date(first + 'T00:00:00Z').getUTCDay()
    const weeks: {
      date: string
      inMonth: boolean
      rides: DriverPayRide[]
      pay: number
      missing: number
    }[][] = []
    let d = addDay(first, -((weekday + 6) % 7))
    while (d <= last) {
      const week = []
      for (let i = 0; i < 7; i++, d = addDay(d, 1)) {
        const day = d.startsWith(month) ? byDay.get(d) : undefined
        const rides = day?.rides ?? []
        week.push({
          date: d,
          inMonth: d.startsWith(month),
          rides,
          pay: day?.pay ?? 0,
          missing: rides.filter(r => this.needsPay(r)).length,
        })
      }
      weeks.push(week)
    }
    return weeks
  })
  protected readonly today = todayInOffice()

  /** A completed ride with no pay typed yet. */
  protected needsPay(r: DriverPayRide): boolean {
    return r.driverPay === null && r.status === 'Completed'
  }

  /** From the month grid to the ride's pay field in the list below. */
  protected goToPay(r: DriverPayRide): void {
    const input = document.getElementById('pay-' + r.bookingId)
    if (input instanceof HTMLInputElement) {
      input.scrollIntoView({ behavior: 'smooth', block: 'center' })
      input.focus({ preventScroll: true })
    }
  }

  protected rideTitle(r: DriverPayRide): string {
    return `${r.reference} · ${r.driverName} · ${r.vehiclePlate}\n${r.pickupAddress} → ${r.dropoffAddress}`
  }

  /** Drivers who have rides this month, for the filter. */
  protected readonly rideDrivers = computed(() => {
    const seen = new Map<string, string>()
    for (const r of this.rides()) seen.set(r.driverId, r.driverName)
    return [...seen.entries()]
      .map(([id, name]) => ({ id, name }))
      .sort((a, b) => a.name.localeCompare(b.name))
  })

  protected readonly total = computed(() =>
    this.lines().reduce((sum, l) => sum + l.payTotal, 0)
  )
  protected readonly missing = computed(() =>
    this.lines().reduce((sum, l) => sum + l.ridesWithoutPay, 0)
  )

  protected setMonth(value: string): void {
    if (isMonth(value)) {
      this.month.set(value)
    }
  }

  protected step(delta: number): void {
    this.month.set(addMonths(this.month(), delta))
  }

  /** Saved when the field loses focus or Enter is pressed; an empty field clears the pay. */
  protected savePay(ride: DriverPayRide, value: string): void {
    const amount = value.trim() === '' ? null : Number(value)
    if (amount === ride.driverPay) {
      return
    }
    if (amount !== null && (!Number.isFinite(amount) || amount < 0)) {
      this.setPayState(ride.bookingId, $localize`Enter an amount of 0 or more.`)
      return
    }
    this.setPayState(ride.bookingId, $localize`Saving…`)
    this.api.setDriverPay(ride.bookingId, amount).subscribe({
      next: () => {
        this.setPayState(ride.bookingId, null)
        this.reload.update(n => n + 1)
      },
      error: err => this.setPayState(ride.bookingId, problemMessage(err)),
    })
  }

  private setPayState(bookingId: string, message: string | null): void {
    this.payState.update(state => {
      const next = { ...state }
      if (message) {
        next[bookingId] = message
      } else {
        delete next[bookingId]
      }
      return next
    })
  }
}
