import { DatePipe, LowerCasePipe } from '@angular/common'
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core'
import { takeUntilDestroyed } from '@angular/core/rxjs-interop'
import { FormBuilder, ReactiveFormsModule } from '@angular/forms'
import { ActivatedRoute, Router, RouterLink } from '@angular/router'
import { MatFormField, MatLabel } from '@angular/material/form-field'
import { MatInput } from '@angular/material/input'
import { MatOption, MatSelect } from '@angular/material/select'
import { MatCheckbox } from '@angular/material/checkbox'
import { CdkConnectedOverlay, CdkOverlayOrigin } from '@angular/cdk/overlay'
import { MatSuffix } from '@angular/material/form-field'
import { Drawer } from 'primeng/drawer'
import { MiniMonthComponent } from '@/features/admin/calendar/mini-month/mini-month.component'
import { addDays } from '@/features/admin/calendar/calendar-layout'
import {
  debounceTime,
  forkJoin,
  map,
  Observable,
  of,
  Subscription,
  switchMap,
} from 'rxjs'
import {
  BookingListItem,
  BookingQuery,
  BookingStatus,
  PagedResult,
} from '@/core/models'
import { AdminDispatchService } from '@/core/services/admin-dispatch.service'
import { todayInOffice } from '@/core/utils/local-time'
import { poll } from '@/core/utils/poll'
import { problemMessage } from '@/core/utils/problem'
import { BOOKING_STATUS_LABEL } from '@/core/utils/status-labels'
import { ButtonComponent } from '@/shared/components/button/button.component'
import { IconComponent } from '@/shared/components/icon/icon.component'
import { StatusBadgeComponent } from '@/shared/components/status-badge/status-badge.component'
import { MoneyPipe } from '@/shared/pipes/money.pipe'
import { BookingDetailComponent } from './booking-detail/booking-detail.component'
import { ADMIN_TEXT } from '@/features/admin/admin-texts'

const PAGE_SIZE = 50
/** Biggest page the API gives: the month view reads them all. */
const MONTH_PAGE = 200

interface MonthDay {
  date: string
  inMonth: boolean
  bookings: BookingListItem[]
  toAssign: number
}

/** All bookings for the dispatcher, refreshed every 30 s. Bookings to assign can be picked into a new shift. */
@Component({
  selector: 'app-bookings',
  imports: [
    MatFormField,
    MatLabel,
    MatInput,
    MatSelect,
    MatOption,
    MatCheckbox,
    DatePipe,
    LowerCasePipe,
    CdkConnectedOverlay,
    CdkOverlayOrigin,
    MatSuffix,
    MiniMonthComponent,
    ReactiveFormsModule,
    RouterLink,
    Drawer,
    BookingDetailComponent,
    ButtonComponent,
    IconComponent,
    StatusBadgeComponent,
    MoneyPipe,
  ],
  templateUrl: './bookings.component.html',
  styleUrl: './bookings.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BookingsComponent {
  protected readonly text = ADMIN_TEXT
  protected readonly tx = {
    select: (reference: string) => $localize`Select ${reference}:reference:`,
  }

  /** Query params from the dashboard links. */
  readonly unassigned = input<string | undefined>(undefined)
  readonly status = input<BookingStatus | undefined>(undefined)

  private readonly api = inject(AdminDispatchService)
  private readonly router = inject(Router)
  private readonly destroyRef = inject(DestroyRef)
  private refresh?: Subscription

  protected readonly statuses = Object.entries(BOOKING_STATUS_LABEL) as [
    BookingStatus,
    string,
  ][]
  protected readonly bookings = signal<BookingListItem[]>([])
  protected readonly total = signal(0)
  protected readonly page = signal(1)
  protected readonly loading = signal(true)
  protected readonly error = signal<string | null>(null)
  protected readonly selected = signal<ReadonlySet<string>>(new Set())
  protected readonly openId = signal<string | null>(null)

  protected readonly pages = computed(() =>
    Math.max(1, Math.ceil(this.total() / PAGE_SIZE))
  )
  protected readonly selectedBookings = computed(() =>
    this.bookings().filter(b => this.selected().has(b.id))
  )

  protected readonly filters = inject(FormBuilder).nonNullable.group({
    from: [todayInOffice()],
    to: [todayInOffice(7)],
    status: ['' as BookingStatus | ''],
    unassigned: [false],
    includeUnpaid: [false],
    search: [''],
  })

  protected readonly today = todayInOffice()
  /** Month: a classic calendar of the month; List: the table with From/To and pages. */
  protected readonly view = signal<'month' | 'list'>('month')
  protected readonly monthShown = signal(todayInOffice().slice(0, 7))
  private readonly monthRange = computed(() => {
    const month = this.monthShown()
    const [y, m] = month.split('-').map(Number)
    const last = new Date(Date.UTC(y, m, 0)).getUTCDate()
    return {
      from: `${month}-01`,
      to: `${month}-${String(last).padStart(2, '0')}`,
    }
  })
  protected readonly monthWeeks = computed<MonthDay[][]>(() => {
    const { from, to } = this.monthRange()
    const byDay = new Map<string, BookingListItem[]>()
    for (const b of [...this.bookings()].sort((a, c) =>
      a.pickupAt.localeCompare(c.pickupAt)
    )) {
      const d = b.pickupAt.slice(0, 10)
      byDay.set(d, [...(byDay.get(d) ?? []), b])
    }
    const weekday = new Date(from + 'T00:00:00Z').getUTCDay()
    const weeks: MonthDay[][] = []
    let d = addDays(from, -((weekday + 6) % 7))
    while (d <= to) {
      const week: MonthDay[] = []
      for (let i = 0; i < 7; i++, d = addDays(d, 1)) {
        const inMonth = d >= from && d <= to
        const bookings = inMonth ? (byDay.get(d) ?? []) : []
        week.push({
          date: d,
          inMonth,
          bookings,
          toAssign: bookings.filter(b => this.canSelect(b)).length,
        })
      }
      weeks.push(week)
    }
    return weeks
  })

  protected setView(view: 'month' | 'list'): void {
    if (view === this.view()) return
    if (view === 'month') {
      this.monthShown.set(this.filters.controls.from.value.slice(0, 7))
    }
    this.view.set(view)
    this.page.set(1)
    this.reload()
  }

  protected shiftMonth(step: number): void {
    const [y, m] = this.monthShown().split('-').map(Number)
    this.monthShown.set(
      new Date(Date.UTC(y, m - 1 + step, 1)).toISOString().slice(0, 7)
    )
    this.reload()
  }

  protected thisMonth(): void {
    this.monthShown.set(todayInOffice().slice(0, 7))
    this.reload()
  }

  /** From the month grid to the list of that day. */
  protected openDay(day: string): void {
    this.view.set('list')
    this.page.set(1)
    // The filters' change reloads the list.
    this.filters.patchValue({ from: day, to: day })
  }

  protected bookingTitle(b: BookingListItem): string {
    return [
      `${b.reference} · ${BOOKING_STATUS_LABEL[b.status]}`,
      b.partnerName ? `${b.clientName} (${b.partnerName})` : b.clientName,
      `${b.pickupLabel} → ${b.dropoffLabel}`,
      b.driverName ? `${b.driverName} · ${b.vehiclePlate}` : '',
    ]
      .filter(Boolean)
      .join('\n')
  }

  /** Which date field's calendar is open. */
  protected readonly picker = signal<'from' | 'to' | null>(null)
  protected readonly pickerAnchor = computed(() =>
    this.picker() === 'to'
      ? this.filters.controls.to.value
      : this.filters.controls.from.value
  )
  /** Rides per day for the months looked at in the calendar (yyyy-MM-dd → count). */
  protected readonly busyDays = signal<Record<string, number>>({})
  private readonly busyLoaded = new Set<string>()

  protected openPicker(field: 'from' | 'to'): void {
    // Fresh counts each time the calendar opens (bookings come in all day).
    this.busyLoaded.clear()
    this.busyDays.set({})
    this.picker.set(field)
    this.loadBusy(this.pickerAnchor().slice(0, 8) + '01')
  }

  /** Loads the highlighted days of the month shown (once per month and visit of the page). */
  protected loadBusy(firstOfMonth: string): void {
    if (this.busyLoaded.has(firstOfMonth)) return
    this.busyLoaded.add(firstOfMonth)
    // The grid shows up to 6 days before and after the month.
    const from = addDays(firstOfMonth, -7)
    const to = addDays(firstOfMonth, 44)
    this.api.bookingDays(from, to).subscribe({
      next: days =>
        this.busyDays.update(b => {
          const next = { ...b }
          for (const d of days) next[d.date] = d.count
          return next
        }),
      error: () => this.busyLoaded.delete(firstOfMonth),
    })
  }

  /** From: that day only (all its rides); To: the end of the period. */
  protected pickDay(day: string): void {
    if (this.picker() === 'to') {
      const from = this.filters.controls.from.value
      this.filters.patchValue(day < from ? { from: day, to: day } : { to: day })
    } else {
      this.filters.patchValue({ from: day, to: day })
    }
    this.picker.set(null)
  }

  constructor() {
    // A booking to show at once (after "New booking").
    const open = inject(ActivatedRoute).snapshot.queryParamMap.get('open')
    if (open) {
      this.openId.set(open)
    }
    effect(() => {
      const unassigned = this.unassigned()
      const status = this.status()
      untracked(() => {
        // Links from the dashboard open the list they describe.
        if (unassigned || status) {
          this.view.set('list')
        }
        if (unassigned) {
          // The same rides as the dashboard: today to the end of the month.
          const today = todayInOffice()
          const [y, m] = today.split('-').map(Number)
          const monthEnd = new Date(Date.UTC(y, m, 0))
            .toISOString()
            .slice(0, 10)
          this.filters.patchValue(
            { unassigned: true, from: today, to: monthEnd },
            { emitEvent: false }
          )
        }
        if (status) {
          this.filters.patchValue(
            { status, includeUnpaid: status === 'AwaitingPayment' },
            { emitEvent: false }
          )
        }
        this.reload()
      })
    })
    this.filters.valueChanges
      .pipe(debounceTime(300), takeUntilDestroyed())
      .subscribe(() => {
        this.page.set(1)
        this.reload()
      })
  }

  protected canSelect(b: BookingListItem): boolean {
    return b.status === 'New' && !b.assignmentId
  }

  protected toggle(b: BookingListItem): void {
    const next = new Set(this.selected())
    if (next.has(b.id)) {
      next.delete(b.id)
    } else {
      next.add(b.id)
    }
    this.selected.set(next)
  }

  /** Opens the shift planner on that day with the chosen bookings ticked. */
  protected planShift(): void {
    const chosen = this.selectedBookings()
    if (!chosen.length) {
      return
    }
    void this.router.navigate(['/admin/shifts'], {
      queryParams: {
        date: chosen[0].pickupAt.slice(0, 10),
        bookings: chosen.map(b => b.id).join(','),
      },
    })
  }

  protected goToPage(page: number): void {
    this.page.set(page)
    this.reload()
  }

  protected onChanged(): void {
    this.reload()
  }

  /** Every page of the query, as one result (the month view shows all bookings of the month). */
  private allPages(
    query: BookingQuery
  ): Observable<PagedResult<BookingListItem>> {
    return this.api.bookings(query).pipe(
      switchMap(first => {
        const pages = Math.ceil(first.total / MONTH_PAGE)
        if (pages <= 1) return of(first)
        return forkJoin(
          Array.from({ length: pages - 1 }, (_, i) =>
            this.api.bookings({ ...query, page: i + 2 })
          )
        ).pipe(
          map(rest => ({
            ...first,
            items: [first, ...rest].flatMap(p => p.items),
          }))
        )
      })
    )
  }

  private reload(): void {
    this.refresh?.unsubscribe()
    const v = this.filters.getRawValue()
    const month = this.view() === 'month'
    const query: BookingQuery = {
      ...v,
      ...(month ? this.monthRange() : {}),
      status: v.status || null,
      page: month ? 1 : this.page(),
      pageSize: month ? MONTH_PAGE : PAGE_SIZE,
    }
    this.loading.set(true)
    this.refresh = poll(
      () => (month ? this.allPages(query) : this.api.bookings(query)),
      undefined,
      err => {
        this.loading.set(false)
        this.error.set(problemMessage(err))
      }
    )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(result => {
        this.loading.set(false)
        this.error.set(null)
        this.bookings.set(result.items)
        this.total.set(result.total)
        // Keep only selections that can still be assigned.
        const assignable = new Set(
          result.items.filter(b => this.canSelect(b)).map(b => b.id)
        )
        this.selected.set(
          new Set([...this.selected()].filter(id => assignable.has(id)))
        )
      })
  }
}
