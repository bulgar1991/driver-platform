import { DatePipe } from '@angular/common'
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  OnInit,
  signal,
} from '@angular/core'
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms'
import { MatCheckbox } from '@angular/material/checkbox'
import {
  MatError,
  MatFormField,
  MatHint,
  MatLabel,
} from '@angular/material/form-field'
import { MatInput } from '@angular/material/input'
import { MatOption, MatSelect } from '@angular/material/select'
import { filter, finalize, of, switchMap } from 'rxjs'
import { Driver, Review, VehicleCategory } from '@/core/models'
import { AdminFleetService } from '@/core/services/admin-fleet.service'
import { ToastService } from '@/core/services/toast.service'
import { VehicleClassService } from '@/core/services/vehicle-class.service'
import { todayInOffice } from '@/core/utils/local-time'
import { problemMessage } from '@/core/utils/problem'
import { ButtonComponent } from '@/shared/components/button/button.component'
import { DatePickerDirective } from '@/shared/components/date-picker'
import {
  DialogComponent,
  DialogOpenDirective,
  DialogService,
} from '@/shared/components/dialog'
import { IconComponent } from '@/shared/components/icon/icon.component'
import { ADMIN_TEXT } from '@/features/admin/admin-texts'
import { PhotoDraft } from '@/features/admin/photo-field/photo-draft'
import { PhotoFieldComponent } from '@/features/admin/photo-field/photo-field.component'

/**
 * Client reviews of rides and drivers, and reviews the office writes in by hand (from Google, a
 * call, an email…) with stars, text and a picture, which can be shown on the website.
 */
@Component({
  selector: 'app-reviews',
  imports: [
    ReactiveFormsModule,
    MatFormField,
    MatLabel,
    MatError,
    MatHint,
    MatInput,
    MatSelect,
    MatOption,
    MatCheckbox,
    DatePipe,
    ButtonComponent,
    DatePickerDirective,
    DialogComponent,
    DialogOpenDirective,
    IconComponent,
    PhotoFieldComponent,
  ],
  templateUrl: './reviews.component.html',
  styleUrl: './reviews.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ReviewsComponent implements OnInit {
  protected readonly text = ADMIN_TEXT
  protected readonly tx = {
    rating: (rating: number | null) =>
      rating ? $localize`${rating}:rating: of 5` : $localize`Not rated yet`,
    star: (n: number) => $localize`${n}:stars: of 5 stars`,
    addTitle: $localize`Add a review`,
    editTitle: $localize`Edit review`,
    photoAlt: $localize`Picture shown with the review`,
  }

  protected readonly api = inject(AdminFleetService)
  private readonly toast = inject(ToastService)
  private readonly dialog = inject(DialogService)
  private readonly classes = inject(VehicleClassService)
  private readonly fb = inject(FormBuilder).nonNullable

  protected readonly stars = [1, 2, 3, 4, 5]
  protected readonly drivers = signal<Driver[]>([])
  protected readonly driverId = signal<string | null>(null)
  protected readonly reviews = signal<Review[]>([])
  protected readonly loading = signal(true)
  protected readonly error = signal<string | null>(null)

  /** undefined: closed; null: a new review; a Review: editing it. */
  protected readonly editing = signal<Review | null | undefined>(undefined)
  protected readonly saving = signal(false)
  protected readonly formError = signal<string | null>(null)
  protected readonly photo = new PhotoDraft()
  protected readonly today = todayInOffice()

  protected readonly form = this.fb.group({
    authorName: ['', [Validators.required, Validators.maxLength(100)]],
    rating: [5, [Validators.min(1), Validators.max(5)]],
    comment: ['', Validators.maxLength(2000)],
    date: [todayInOffice()],
    driverId: [''],
    vehicleCategory: [''],
    publish: [true],
  })

  protected readonly categories = computed(() =>
    this.classes
      .classes()
      .filter(c => c.isActive)
      .map(c => ({
        value: c.category as VehicleCategory,
        label: ADMIN_TEXT.categories[c.category],
      }))
  )

  protected readonly answered = computed(() =>
    this.reviews().filter(r => r.rating !== null)
  )
  protected readonly average = computed(() => {
    const rated = this.answered()
    return rated.length
      ? rated.reduce((sum, r) => sum + r.rating!, 0) / rated.length
      : null
  })

  ngOnInit(): void {
    this.api.drivers(true).subscribe({ next: d => this.drivers.set(d) })
    this.load()
  }

  protected filter(driverId: string): void {
    this.driverId.set(driverId || null)
    this.load()
  }

  protected add(): void {
    this.form.reset({
      authorName: '',
      rating: 5,
      comment: '',
      date: this.today,
      driverId: this.driverId() ?? '',
      vehicleCategory: '',
      publish: true,
    })
    this.photo.reset(null)
    this.formError.set(null)
    this.editing.set(null)
  }

  protected edit(review: Review): void {
    this.form.reset({
      authorName: review.clientName,
      rating: review.rating ?? 5,
      comment: review.comment ?? '',
      date: (review.submittedAt ?? review.sentAt).slice(0, 10),
      driverId: review.driverId ?? '',
      vehicleCategory: review.vehicleCategory ?? '',
      publish: review.published,
    })
    this.photo.reset(this.api.photoUrl(review.photoId))
    this.formError.set(null)
    this.editing.set(review)
  }

  protected setRating(n: number): void {
    this.form.controls.rating.setValue(n)
    this.form.controls.rating.markAsDirty()
  }

  protected close(): void {
    this.editing.set(undefined)
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched()
      return
    }
    const v = this.form.getRawValue()
    const editing = this.editing()
    const request = {
      authorName: v.authorName.trim(),
      rating: v.rating,
      comment: v.comment.trim() || null,
      date: v.date || null,
      driverId: v.driverId || null,
      vehicleCategory: (v.vehicleCategory || null) as VehicleCategory | null,
      publish: v.publish,
    }
    this.saving.set(true)
    this.formError.set(null)
    ;(editing
      ? this.api.updateReview(editing.id, request)
      : this.api.addReview(request)
    )
      .pipe(
        switchMap(saved => {
          // From here on it exists: if the picture fails, saving again updates it.
          this.editing.set(saved)
          const photo = this.photo.change()
          return photo === undefined
            ? of(saved)
            : this.api.setReviewPhoto(saved.id, photo)
        }),
        finalize(() => this.saving.set(false))
      )
      .subscribe({
        next: () => {
          this.editing.set(undefined)
          this.toast.success($localize`Review saved.`)
          this.load()
        },
        error: err => this.formError.set(problemMessage(err)),
      })
  }

  protected remove(review: Review): void {
    this.dialog
      .confirm({
        title: $localize`Delete this review?`,
        message: $localize`The review by ${review.clientName}:author: is removed from the panel and the website.`,
        confirm: $localize`Delete`,
      })
      .pipe(
        filter(Boolean),
        switchMap(() => this.api.deleteReview(review.id))
      )
      .subscribe({
        next: () => {
          this.toast.success($localize`Review deleted.`)
          this.load()
        },
        error: err => this.toast.error(problemMessage(err)),
      })
  }

  private load(): void {
    this.loading.set(true)
    this.api
      .reviews(this.driverId())
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: r => this.reviews.set(r),
        error: err => this.error.set(problemMessage(err)),
      })
  }
}
