import { DatePipe } from '@angular/common'
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  input,
  output,
  signal,
  untracked,
} from '@angular/core'
import { todayInOffice } from '@/core/utils/local-time'
import { IconComponent } from '@/shared/components/icon/icon.component'
import { MiniMonthComponent } from '@/features/admin/calendar/mini-month/mini-month.component'

export type DatePickerMode = 'date' | 'month' | 'datetime-local'

/** The popup of a date field: a month to pick a day from, or a year to pick a month from. */
@Component({
  selector: 'app-date-picker-panel',
  imports: [DatePipe, IconComponent, MiniMonthComponent],
  template: `
    <div
      class="date-panel"
      role="dialog"
      i18n-aria-label
      aria-label="Choose a date">
      @if (mode() === 'month') {
        <div class="date-panel__head">
          <button
            type="button"
            class="date-panel__nav"
            i18n-aria-label
            aria-label="Previous year"
            (click)="year.set(year() - 1)"
            ><app-icon name="arrow-left"
          /></button>
          <span class="date-panel__title">{{ year() }}</span>
          <button
            type="button"
            class="date-panel__nav"
            i18n-aria-label
            aria-label="Next year"
            (click)="year.set(year() + 1)"
            ><app-icon name="arrow-right"
          /></button>
        </div>
        <div class="date-panel__months">
          @for (m of months(); track m) {
            <button
              type="button"
              class="date-panel__month"
              [class.date-panel__month--on]="m === value().slice(0, 7)"
              [class.date-panel__month--now]="m === today.slice(0, 7)"
              (click)="picked.emit(m)">
              {{ m + '-01' | date: 'MMM' }}
            </button>
          }
        </div>
      } @else {
        <app-mini-month
          [anchor]="day() || today"
          [from]="day()"
          [to]="day()"
          [today]="today"
          (picked)="pickDay($event)" />
      }
      <div class="date-panel__foot">
        <button type="button" class="date-panel__link" (click)="pickToday()"
          ><ng-container i18n>Today</ng-container></button
        >
        @if (clearable() && value()) {
          <button
            type="button"
            class="date-panel__link"
            (click)="picked.emit('')"
            ><ng-container i18n>Clear</ng-container></button
          >
        }
      </div>
    </div>
  `,
  styles: `
    .date-panel {
      @apply w-72 rounded-sm border border-ink-600 bg-ink-900 p-3 shadow-xl;
    }
    .date-panel__head {
      @apply mb-2 flex items-center justify-between;
    }
    .date-panel__title {
      @apply text-xs uppercase tracking-widest text-ivory;
    }
    .date-panel__nav {
      @apply flex h-7 w-7 items-center justify-center rounded-sm text-ivory-400 transition-colors hover:bg-ink-700 hover:text-gold;
    }
    .date-panel__months {
      @apply grid grid-cols-3 gap-1;
    }
    .date-panel__month {
      @apply h-9 rounded-sm text-xs capitalize text-ivory-200 transition-colors hover:bg-ink-700;
    }
    .date-panel__month--now {
      @apply ring-1 ring-gold;
    }
    .date-panel__month--on {
      @apply bg-gold font-semibold text-ink-950 hover:bg-gold-300;
    }
    .date-panel__foot {
      @apply mt-2 flex justify-between border-t border-ink-700 pt-2;
    }
    .date-panel__link {
      @apply text-xs uppercase tracking-widest text-gold hover:underline;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DatePickerPanelComponent {
  readonly mode = input<DatePickerMode>('date')
  /** The field's value: yyyy-MM-dd, yyyy-MM or yyyy-MM-ddTHH:mm. */
  readonly value = input('')
  readonly clearable = input(true)
  readonly picked = output<string>()

  protected readonly today = todayInOffice()
  protected readonly year = signal(Number(this.today.slice(0, 4)))
  protected readonly day = computed(() =>
    /^\d{4}-\d{2}-\d{2}/.test(this.value()) ? this.value().slice(0, 10) : ''
  )
  protected readonly months = computed(() =>
    Array.from(
      { length: 12 },
      (_, i) => `${this.year()}-${String(i + 1).padStart(2, '0')}`
    )
  )

  constructor() {
    effect(() => {
      const v = this.value()
      untracked(() => {
        if (/^\d{4}/.test(v)) this.year.set(Number(v.slice(0, 4)))
      })
    })
  }

  protected pickDay(date: string): void {
    if (this.mode() === 'datetime-local') {
      const time = /T(\d{2}:\d{2})/.exec(this.value())?.[1] ?? '09:00'
      this.picked.emit(`${date}T${time}`)
    } else {
      this.picked.emit(date)
    }
  }

  protected pickToday(): void {
    if (this.mode() === 'month') {
      this.picked.emit(this.today.slice(0, 7))
    } else {
      this.pickDay(this.today)
    }
  }
}
