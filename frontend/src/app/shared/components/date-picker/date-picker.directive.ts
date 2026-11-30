import {
  ComponentRef,
  DestroyRef,
  Directive,
  ElementRef,
  inject,
  Injector,
} from '@angular/core'
import { Overlay, OverlayRef } from '@angular/cdk/overlay'
import { ComponentPortal } from '@angular/cdk/portal'
import {
  DatePickerMode,
  DatePickerPanelComponent,
} from './date-picker-panel.component'

/**
 * Every date, month and date-time field opens a small calendar on click, instead of making people
 * change the numbers by hand. The value is written back as if typed (input + change events), so
 * ngModel, reactive forms and (change) handlers all see it. Touch devices keep their native picker;
 * the keyboard still types as before. Opt out with `appNoDatePicker`.
 */
@Directive({
  selector:
    'input[type=date]:not([appNoDatePicker]), input[type=month]:not([appNoDatePicker]), input[type=datetime-local]:not([appNoDatePicker])',
  host: {
    '(touchstart)': 'touchedAt = Date.now()',
    '(mousedown)': 'onMouseDown($event)',
    '(click)': 'onClick($event)',
    '(keydown)': 'onKeydown($event)',
    '[attr.aria-haspopup]': '"dialog"',
  },
})
export class DatePickerDirective {
  private readonly el = inject<ElementRef<HTMLInputElement>>(ElementRef)
  private readonly overlay = inject(Overlay)
  private readonly injector = inject(Injector)
  private ref?: OverlayRef
  private panel?: ComponentRef<DatePickerPanelComponent>
  protected touchedAt = 0

  constructor() {
    inject(DestroyRef).onDestroy(() => this.ref?.dispose())
  }

  private get input(): HTMLInputElement {
    return this.el.nativeElement
  }

  private get usable(): boolean {
    return (
      !this.input.disabled &&
      !this.input.readOnly &&
      Date.now() - this.touchedAt > 800
    )
  }

  protected onMouseDown(event: MouseEvent): void {
    if (event.button !== 0 || !this.usable) return
    if (this.input.type !== 'datetime-local') {
      // No fiddling with day/month/year segments: the calendar does it.
      event.preventDefault()
      this.input.focus({ preventScroll: true })
    }
    if (this.ref?.hasAttached()) {
      this.close()
    } else {
      this.open()
    }
  }

  /** Stops the browser's own picker opening on top of ours. */
  protected onClick(event: MouseEvent): void {
    if (this.usable) event.preventDefault()
  }

  protected onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Escape' && this.ref?.hasAttached()) {
      event.stopPropagation()
      this.close()
    } else if (
      (event.altKey && event.key === 'ArrowDown') ||
      event.key === 'F4'
    ) {
      event.preventDefault()
      this.open()
    }
  }

  private open(): void {
    if (this.ref?.hasAttached()) return
    const anchor =
      this.input.closest<HTMLElement>('.mat-mdc-text-field-wrapper') ??
      this.input
    if (!this.ref) {
      this.ref = this.create(anchor)
    }
    this.panel = this.ref.attach(
      new ComponentPortal(DatePickerPanelComponent, null, this.injector)
    )
    this.panel.setInput('mode', this.input.type as DatePickerMode)
    this.panel.setInput('value', this.input.value)
    this.panel.setInput('clearable', !this.input.required)
    this.panel.instance.picked.subscribe(value => this.write(value))
  }

  private create(anchor: HTMLElement): OverlayRef {
    const ref = this.overlay.create({
      hasBackdrop: true,
      backdropClass: 'cdk-overlay-transparent-backdrop',
      scrollStrategy: this.overlay.scrollStrategies.reposition(),
      positionStrategy: this.overlay
        .position()
        .flexibleConnectedTo(anchor)
        .withPush(true)
        .withPositions([
          {
            originX: 'start',
            originY: 'bottom',
            overlayX: 'start',
            overlayY: 'top',
            offsetY: 4,
          },
          {
            originX: 'start',
            originY: 'top',
            overlayX: 'start',
            overlayY: 'bottom',
            offsetY: -4,
          },
          {
            originX: 'end',
            originY: 'bottom',
            overlayX: 'end',
            overlayY: 'top',
            offsetY: 4,
          },
        ]),
    })
    ref.backdropClick().subscribe(() => this.close())
    ref.keydownEvents().subscribe(e => {
      if (e.key === 'Escape') this.close()
    })
    return ref
  }

  private write(value: string): void {
    this.input.value = value
    this.input.dispatchEvent(new Event('input', { bubbles: true }))
    this.input.dispatchEvent(new Event('change', { bubbles: true }))
    this.close()
    this.input.focus({ preventScroll: true })
  }

  private close(): void {
    this.ref?.detach()
    this.panel = undefined
  }
}
