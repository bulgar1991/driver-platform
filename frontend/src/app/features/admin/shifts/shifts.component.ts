import { DatePipe, formatDate, LowerCasePipe } from '@angular/common'
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  LOCALE_ID,
  signal,
  untracked,
} from '@angular/core'
import { takeUntilDestroyed } from '@angular/core/rxjs-interop'
import { Drawer } from 'primeng/drawer'
import { FormsModule } from '@angular/forms'
import { Router } from '@angular/router'
import { MatFormField } from '@angular/material/form-field'
import { MatInput } from '@angular/material/input'
import {
  DialogComponent,
  DialogOpenDirective,
} from '@/shared/components/dialog'
import { combineLatest, Subscription } from 'rxjs'
import { BookingListItem, Shift, ShiftResult } from '@/core/models'
import { AdminDispatchService } from '@/core/services/admin-dispatch.service'
import { ToastService } from '@/core/services/toast.service'
import { todayInOffice } from '@/core/utils/local-time'
import { poll } from '@/core/utils/poll'
import { problemMessage } from '@/core/utils/problem'
import { ButtonComponent } from '@/shared/components/button/button.component'
import { IconComponent } from '@/shared/components/icon/icon.component'
import {
  ShiftCardComponent,
  ShiftStatusChange,
} from './shift-card/shift-card.component'
import { ShiftEditorComponent } from './shift-editor/shift-editor.component'
import { SHIFT_STATUS_LABEL } from '@/core/utils/status-labels'
import { ADMIN_TEXT } from '@/features/admin/admin-texts'
import { DatePickerDirective } from '@/shared/components/date-picker'

type ShiftsView = 'month' | 'day'

interface MonthDay {
  date: string
  inMonth: boolean
  shifts: Shift[]
  unassigned: BookingListItem[]
}

/**
 * Dispatch: the rides still to assign on the left (only new, unassigned and not yet past), the
 * shifts on the right. Opens on the whole current month; a day can be opened on its own.
 */
interface DayBar {
  shift: Shift
  /** Position on the day, in % of the hours shown. */
  left: number
  width: number
  /** Its rides, placed inside the bar (in % of the shift). */
  rides: { booking: BookingListItem; left: number; width: number }[]
}

@Component({
  selector: 'app-shifts',
  imports: [
    DatePickerDirective,
    MatFormField,
    MatInput,
    DialogComponent,
    DialogOpenDirective,
    DatePipe,
    LowerCasePipe,
    FormsModule,
    ButtonComponent,
    IconComponent,
    ShiftCardComponent,
    ShiftEditorComponent,
    Drawer,
  ],
  templateUrl: './shifts.component.html',
  styleUrl: './shifts.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShiftsComponent {
  protected readonly text = ADMIN_TEXT
  protected readonly tx = {
    editShift: $localize`Edit shift`,
    newShift: $localize`New shift`,
    newShiftWith: (reference: string) =>
      $localize`New shift with ${reference}:reference:`,
  }

  /** Query params: the view, the day or month, and bookings ticked on the Bookings page. */
  readonly view = input<string | undefined>(undefined)
  readonly date = input<string | undefined>(undefined)
  readonly month = input<string | undefined>(undefined)
  readonly bookings = input<string | undefined>(undefined)

  private readonly toast = inject(ToastService)
  private readonly api = inject(AdminDispatchService)
  private readonly router = inject(Router)
  private readonly destroyRef = inject(DestroyRef)
  private refresh?: Subscription

  protected readonly mode = signal<ShiftsView>('month')
  /** Set when the day is picked on this page (Day button, arrows, a day number), not by a link. */
  private dayFromPage = false
  protected readonly day = signal(todayInOffice())
  protected readonly monthShown = signal(todayInOffice().slice(0, 7))
  /** First and last day loaded. */
  protected readonly range = computed(() => {
    if (this.mode() === 'day') {
      return { from: this.day(), to: this.day() }
    }
    const [y, m] = this.monthShown().split('-').map(Number)
    const last = new Date(Date.UTC(y, m, 0)).getUTCDate()
    return {
      from: `${this.monthShown()}-01`,
      to: `${this.monthShown()}-${String(last).padStart(2, '0')}`,
    }
  })
  protected readonly shifts = signal<Shift[]>([])
  protected readonly unassigned = signal<BookingListItem[]>([])
  protected readonly loading = signal(true)
  protected readonly message = signal<{
    text: string
    error: boolean
    warnings?: string[]
  } | null>(null)
  protected readonly busyId = signal<string | null>(null)
  /** The shift opened from the day calendar, in the side panel with all its details. */
  protected readonly openShiftId = signal<string | null>(null)
  protected readonly openShift = computed(
    () => this.shifts().find(s => s.id === this.openShiftId()) ?? null
  )
  /** The day as a calendar: the hours across, one row per driver, each shift a bar at its time. */
  protected readonly dayHours = computed(() => {
    const day = this.day()
    let first = 6
    let last = 22
    for (const s of this.shifts()) {
      first = Math.min(first, Math.floor(this.hourOf(s.startsAt, day)))
      last = Math.max(last, Math.ceil(this.hourOf(s.endsAt, day)))
    }
    return Array.from({ length: last - first }, (_, i) => first + i)
  })
  protected readonly dayRows = computed(() => {
    const day = this.day()
    const hours = this.dayHours()
    const first = hours[0]
    const span = hours.length
    const rows = new Map<string, { driverName: string; bars: DayBar[] }>()
    for (const s of [...this.shifts()].sort((a, b) =>
      a.startsAt.localeCompare(b.startsAt)
    )) {
      const start = this.hourOf(s.startsAt, day)
      const end = Math.max(this.hourOf(s.endsAt, day), start + 0.25)
      const row = rows.get(s.driverId) ?? { driverName: s.driverName, bars: [] }
      const length = end - start
      const rides = [...s.bookings]
        .sort((a, b) => a.pickupAt.localeCompare(b.pickupAt))
        .map(b => {
          const from = Math.min(
            Math.max(this.hourOf(this.localTime(b.pickupAt), day), start),
            end
          )
          const to = Math.min(
            Math.max(from + b.durationMinutes / 60, from + 0.1),
            end
          )
          return {
            booking: b,
            left: ((from - start) / length) * 100,
            width: Math.max(((to - from) / length) * 100, 4),
          }
        })
      row.bars.push({
        shift: s,
        left: ((start - first) / span) * 100,
        width: (length / span) * 100,
        rides,
      })
      rows.set(s.driverId, row)
    }
    return [...rows.values()].sort((a, b) =>
      a.driverName.localeCompare(b.driverName)
    )
  })

  protected readonly editorOpen = signal(false)
  protected readonly editing = signal<Shift | null>(null)
  protected readonly preselected = signal<string[]>([])

  /** The month's shifts by day, only days that have some. */
  protected readonly shiftDays = computed(() => {
    const byDay = new Map<string, Shift[]>()
    for (const s of [...this.shifts()].sort((a, b) =>
      a.startsAt.localeCompare(b.startsAt)
    )) {
      byDay.set(s.shiftDate, [...(byDay.get(s.shiftDate) ?? []), s])
    }
    return [...byDay.entries()]
      .sort(([a], [b]) => a.localeCompare(b))
      .map(([date, shifts]) => ({ date, shifts }))
  })

  /** The month as a classic calendar, Monday → Sunday: each day with its shifts and rides to assign. */
  protected readonly monthWeeks = computed<MonthDay[][]>(() => {
    const { from, to } = this.range()
    const shifts = this.shiftDays()
    const byDay = new Map(shifts.map(g => [g.date, g.shifts]))
    const open = new Map<string, BookingListItem[]>()
    for (const b of this.unassigned()) {
      const d = b.pickupAt.slice(0, 10)
      open.set(d, [...(open.get(d) ?? []), b])
    }
    const addDay = (d: string, n: number) =>
      new Date(Date.parse(d + 'T00:00:00Z') + n * 86_400_000)
        .toISOString()
        .slice(0, 10)
    const weekday = new Date(from + 'T00:00:00Z').getUTCDay()
    const weeks: MonthDay[][] = []
    let d = addDay(from, -((weekday + 6) % 7))
    while (d <= to) {
      const week: MonthDay[] = []
      for (let i = 0; i < 7; i++, d = addDay(d, 1)) {
        const inMonth = d >= from && d <= to
        week.push({
          date: d,
          inMonth,
          shifts: inMonth ? (byDay.get(d) ?? []) : [],
          unassigned: inMonth ? (open.get(d) ?? []) : [],
        })
      }
      weeks.push(week)
    }
    return weeks
  })
  protected readonly today = todayInOffice()
  protected readonly statusLabel = SHIFT_STATUS_LABEL
  /** Day picked with + in the month grid: the editor offers that day's rides. */
  private readonly editorDay = signal<string | null>(null)

  /** A shift is one day: the editor offers the rides of that day only. */
  protected readonly candidates = computed(() => {
    const day =
      this.editing()?.shiftDate ??
      this.editorDay() ??
      this.unassigned()
        .find(b => b.id === this.preselected()[0])
        ?.pickupAt.slice(0, 10)
    return day
      ? this.unassigned().filter(b => b.pickupAt.startsWith(day))
      : this.unassigned()
  })

  constructor() {
    effect(() => {
      const view = this.view()
      const date = this.date()
      const month = this.month()
      const bookings = this.bookings()
      untracked(() => {
        const validDay = !!date && /^\d{4}-\d{2}-\d{2}$/.test(date)
        if (validDay) {
          this.day.set(date)
        }
        // Month by default, also after a reload. The day only when chosen on this page, or when a
        // link asks for it (?view=day&date=…); a date alone picks its month.
        this.mode.set(
          validDay && (view === 'day' || this.dayFromPage) ? 'day' : 'month'
        )
        this.dayFromPage = false
        if (month && /^\d{4}-\d{2}$/.test(month)) {
          this.monthShown.set(month)
        } else if (validDay) {
          this.monthShown.set(date.slice(0, 7))
        } else {
          this.monthShown.set(todayInOffice().slice(0, 7))
        }
        if (bookings) {
          this.preselected.set(bookings.split(',').filter(Boolean))
          this.editing.set(null)
          this.editorOpen.set(true)
        }
        this.reload()
      })
    })
  }

  protected changeDay(value: string): void {
    if (value) {
      this.dayFromPage = true
      void this.router.navigate([], { queryParams: { date: value } })
    }
  }

  protected changeMonth(value: string): void {
    if (/^\d{4}-\d{2}$/.test(value)) {
      void this.router.navigate([], {
        queryParams: { view: 'month', month: value },
      })
    }
  }

  protected shiftMonth(step: number): void {
    const [y, m] = this.monthShown().split('-').map(Number)
    this.changeMonth(
      new Date(Date.UTC(y, m - 1 + step, 1)).toISOString().slice(0, 7)
    )
  }

  protected setMode(mode: ShiftsView): void {
    if (mode === 'day') {
      const today = todayInOffice()
      this.changeDay(
        today.startsWith(this.monthShown()) ? today : `${this.monthShown()}-01`
      )
    } else {
      this.changeMonth(this.day().slice(0, 7))
    }
  }

  private readonly locale = inject(LOCALE_ID)

  /** Hours since the start of `day` (office time), kept inside the day for shifts crossing midnight. */
  private hourOf(at: string, day: string): number {
    if (at.slice(0, 10) < day) return 0
    if (at.slice(0, 10) > day) return 24
    return Number(at.slice(11, 13)) + Number(at.slice(14, 16)) / 60
  }

  /** A pickup (with its zone) as office "yyyy-MM-ddTHH:mm", like the shift times. */
  private localTime(at: string): string {
    return formatDate(at, "yyyy-MM-dd'T'HH:mm", this.locale)
  }

  /** From the side panel to the shift editor. */
  protected editOpenShift(shift: Shift): void {
    this.openShiftId.set(null)
    this.editShift(shift)
  }

  private hm(at: string): string {
    return formatDate(at, 'HH:mm', this.locale)
  }

  protected shiftTitle(s: Shift): string {
    return [
      `${this.hm(s.startsAt)}–${this.hm(s.endsAt)} · ${SHIFT_STATUS_LABEL[s.status]}`,
      s.driverName,
      `${s.vehicleLabel} · ${s.vehiclePlate}`,
      ...s.bookings.map(
        b =>
          `${this.hm(b.pickupAt)} ${b.reference} · ${b.pickupLabel} → ${b.dropoffLabel}`
      ),
    ].join('\n')
  }

  protected rideTitle(b: BookingListItem): string {
    return `${b.reference} · ${b.pickupLabel} → ${b.dropoffLabel} · ${b.passengers} pax · ${b.clientName}`
  }

  private currentParams(): Record<string, string> {
    // The day is not kept in the address: a reload or a link back opens the month again.
    return this.mode() === 'day'
      ? { date: this.day() }
      : { month: this.monthShown() }
  }

  protected shiftDay(days: number): void {
    const d = new Date(`${this.day()}T12:00:00Z`)
    d.setUTCDate(d.getUTCDate() + days)
    this.changeDay(d.toISOString().slice(0, 10))
  }

  protected newShift(ids: string[] = [], day: string | null = null): void {
    this.editorDay.set(day)
    this.editing.set(null)
    this.preselected.set(ids)
    this.editorOpen.set(true)
  }

  protected editShift(shift: Shift): void {
    this.editorDay.set(null)
    this.editing.set(shift)
    this.preselected.set([])
    this.editorOpen.set(true)
  }

  protected closeEditor(): void {
    this.editorOpen.set(false)
    // Drop the "bookings" query param so a reload does not reopen the editor.
    if (this.bookings()) {
      this.dayFromPage = this.mode() === 'day'
      void this.router.navigate([], { queryParams: this.currentParams() })
    }
  }

  protected onSaved(result: ShiftResult): void {
    this.closeEditor()
    const text = $localize`Shift for ${result.shift.driverName}:driver: saved.`
    // Warnings (overtime, documents…) need reading: they stay on the page.
    if (result.warnings.length) {
      this.message.set({ text, error: false, warnings: result.warnings })
    } else {
      this.message.set(null)
      this.toast.success(text)
    }
    this.reload()
  }

  protected onStatusChange(change: ShiftStatusChange): void {
    this.busyId.set(change.shift.id)
    this.api
      .setShiftStatus(change.shift.id, change.status, change.reason)
      .subscribe({
        next: () => {
          this.busyId.set(null)
          this.message.set(null)
          this.toast.success(
            change.status === 'Sent'
              ? $localize`Shift sent to ${change.shift.driverName}:driver: on WhatsApp and email. The card shows what was delivered.`
              : $localize`Shift for ${change.shift.driverName}:driver:: ${SHIFT_STATUS_LABEL[change.status]}:status:.`
          )
          this.reload()
        },
        error: err => {
          this.busyId.set(null)
          this.message.set({ text: problemMessage(err), error: true })
        },
      })
  }

  private reload(): void {
    this.refresh?.unsubscribe()
    const { from, to } = this.range()
    this.loading.set(true)
    this.refresh = poll(
      () =>
        combineLatest([
          this.api.shifts(from, to),
          this.api.bookings({
            from,
            to,
            unassigned: true,
            upcoming: true,
            pageSize: 200,
          }),
        ]),
      undefined,
      err => this.message.set({ text: problemMessage(err), error: true })
    )
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(([shifts, bookings]) => {
        this.loading.set(false)
        this.shifts.set(shifts)
        this.unassigned.set(bookings.items)
      })
  }
}
