import { Slider as RadixSlider } from 'radix-ui'
import { cx } from '../../lib/cx'
import styles from './Slider.module.css'

type SliderProps = {
  label: string
  /** Từ 0 đến 100. */
  value: number
  onValueChange: (value: number) => void
  className?: string
}

/** Thanh kéo chọn phần trăm, mỗi nấc 5%. */
export function Slider({ label, value, onValueChange, className }: SliderProps) {
  return (
    <RadixSlider.Root
      value={[value]}
      onValueChange={([next]) => next !== undefined && onValueChange(next)}
      step={5}
      className={cx(styles.slider, className)}
    >
      <RadixSlider.Track className={styles.track}>
        <RadixSlider.Range className={styles.range} />
      </RadixSlider.Track>
      <RadixSlider.Thumb className={styles.thumb} aria-label={label} aria-valuetext={`${value}%`} />
    </RadixSlider.Root>
  )
}
